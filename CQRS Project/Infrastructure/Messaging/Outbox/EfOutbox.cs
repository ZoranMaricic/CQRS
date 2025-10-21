using Humanizer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Messaging.Dispatchers;
using Nodi.Shared.Abstractions.Messaging.Outbox;
using Nodi.Shared.Abstractions.Modules;
using Nodi.Shared.Abstractions.Serializers;
using Nodi.Shared.Abstractions.Time;
using Nodi.Shared.Infrastructure.Contexts;
using Nodi.Shared.Infrastructure.Messaging.Contexts;
using Nodi.Shared.Infrastructure.Messaging.Dispatchers;

namespace Nodi.Shared.Infrastructure.Messaging.Outbox;

public sealed class EfOutbox<T>(
    T dbContext,
    IMessageContextRegistry messageContextRegistry,
    IMessageContextProvider messageContextProvider,
    IClock clock,
    IModuleClient moduleClient,
    IAsyncMessageDispatcher asyncMessageDispatcher,
    IJsonSerializer jsonSerializer,
    IOptions<MessagingOptions> messagingOptions,
    IOptions<OutboxOptions> outboxOptions,
    ILogger<EfOutbox<T>> logger)
    : IOutbox
    where T : DbContext
{
    private readonly DbSet<OutboxMessage> _set = dbContext.Set<OutboxMessage>();
    private readonly bool _useAsyncDispatcher = messagingOptions.Value.UseAsyncDispatcher;

    public bool Enabled { get; } = outboxOptions.Value.Enabled;

    public async Task SaveAsync(params IMessage[] messages)
    {
        var module = dbContext.GetModuleName();
        if (!Enabled)
        {
            logger.LogWarning($"Outbox is disabled ('{module}'), outgoing messages won't be saved.");
            return;
        }

        if (messages is null || !messages.Any())
        {
            logger.LogWarning($"No messages have been provided to be saved to the outbox ('{module}').");
            return;
        }

        var outboxMessages = messages.Where(x => x is not null)
            .Select(x =>
            {
                var context = messageContextProvider.Get(x);
                return new OutboxMessage
                {
                    Id = context.MessageId,
                    CorrelationId = context.UserContext.CorrelationId,
                    Name = x.GetType().Name.Underscore(),
                    Data = jsonSerializer.Serialize((object)x),
                    Type = x.GetType().AssemblyQualifiedName,
                    CreatedAt = clock.UtcNow(),
                    TraceId = context.UserContext.TraceId,
                    UserId = context.UserContext.Identity.UserId
                };
            }).ToArray();

        if (!outboxMessages.Any())
        {
            logger.LogWarning($"No messages have been provided to be saved to the outbox ('{module}').");
            return;
        }

        await _set.AddRangeAsync(outboxMessages);
        await dbContext.SaveChangesAsync();
        logger.LogInformation($"Saved {outboxMessages.Length} messages to the outbox ('{module}').");
    }

    public async Task PublishUnsentAsync()
    {
        var module = dbContext.GetModuleName();
        if (!Enabled)
        {
            logger.LogWarning($"Outbox is disabled ('{module}'), outgoing messages won't be sent.");
            return;
        }
            
        var unsentMessages = await _set.Where(x => x.SentAt == null).ToListAsync();
        if (!unsentMessages.Any())
        {
            logger.LogTrace($"No unsent messages found in outbox ('{module}').");
            return;
        }

        logger.LogTrace($"Found {unsentMessages.Count} unsent messages in outbox ('{module}'), sending...");
        foreach (var outboxMessage in unsentMessages)
        {
            var type = Type.GetType(outboxMessage.Type);
            var message = jsonSerializer.Deserialize(outboxMessage.Data, type) as IMessage;
            if (message is null)
            {
                logger.LogError($"Invalid message type in outbox ('{module}'): '{type.Name}', name: '{outboxMessage.Name}', " +
                                 $"ID: '{outboxMessage.Id}' ('{module}').");
                continue;
            }

            var messageId = outboxMessage.Id;
            var correlationId = outboxMessage.CorrelationId;
            var sentAt = clock.UtcNow();
            var name = message.GetType().Name.Underscore();
            messageContextRegistry.Set(message, new MessageContext(messageId, new UserContext(correlationId, outboxMessage.TraceId,
                new IdentityContext(outboxMessage.UserId))));
                
            logger.LogInformation("Publishing a message from outbox ('{Module}'): {Name} [Message ID: {MessageId}, Correlation ID: {CorrelationId}]...",
                module, name, messageId, correlationId);

            if (_useAsyncDispatcher)
            {
                await asyncMessageDispatcher.PublishAsync(message);
            }
            else
            {
                await moduleClient.PublishAsync(message, default);
            }
                
            outboxMessage.SentAt = sentAt;
            _set.Update(outboxMessage);
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task CleanupAsync(DateTime? to = null)
    {
        var module = dbContext.GetModuleName();
        if (!Enabled)
        {
            logger.LogWarning($"Outbox is disabled ('{module}'), outgoing messages won't be cleaned up.");
            return;
        }

        var dateTo = to ?? clock.UtcNow();
        var sentMessages = await _set.Where(x => x.SentAt != null && x.CreatedAt <= dateTo).ToListAsync();
        if (!sentMessages.Any())
        {
            logger.LogTrace($"No sent messages found in outbox ('{module}') till: {dateTo}.");
            return;
        }

        logger.LogTrace($"Found {sentMessages.Count} sent messages in outbox ('{module}') till: {dateTo}, cleaning up...");
        _set.RemoveRange(sentMessages);
        await dbContext.SaveChangesAsync();
        logger.LogTrace($"Removed {sentMessages.Count} sent messages from outbox ('{module}') till: {dateTo}.");
    }
}