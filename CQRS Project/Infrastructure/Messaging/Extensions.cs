using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Messaging.Brokers;
using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Messaging.Dispatchers;
using Nodi.Shared.Infrastructure.Messaging.Brokers;
using Nodi.Shared.Infrastructure.Messaging.Contexts;
using Nodi.Shared.Infrastructure.Messaging.Dispatchers;

namespace Nodi.Shared.Infrastructure.Messaging;

public static class Extensions
{
    private const string SectionName = "messaging";
        
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTransient<IMessageBroker, InMemoryMessageBroker>();
        services.AddTransient<IAsyncMessageDispatcher, AsyncMessageDispatcher>();
        services.AddSingleton<IMessageChannel, MessageChannel>();
        services.AddSingleton<IMessageContextProvider, MessageContextProvider>();
        services.AddSingleton<IMessageContextRegistry, MessageContextRegistry>();

        var section = configuration.GetSection(SectionName);
        var messagingOptions = section.GetOptions<MessagingOptions>();
        services.Configure<MessagingOptions>(section);

        if (messagingOptions.UseAsyncDispatcher)
        {
            services.AddHostedService<AsyncDispatcherJob>();
        }
            
        return services;
    }
}