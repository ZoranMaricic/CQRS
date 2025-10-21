using Nodi.Shared.Abstractions.Events;

namespace Nodi.Shared.Events.Customers;

public record UpdateConsumerExactIdEvent(Guid ConsumerId, Guid ExactId) : IEvent;