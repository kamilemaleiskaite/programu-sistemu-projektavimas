namespace TeamChat.Shared.Events;

/// <summary>Something that happened in a bounded context (design 5.3, Figure 5.3).</summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}

/// <summary>
/// Port for publishing domain events (design 5.1 point 4, Observer pattern in 5.5).
/// Publishers never know which subscribers react.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent;
}

/// <summary>A subscriber of one event type.</summary>
public interface IEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
