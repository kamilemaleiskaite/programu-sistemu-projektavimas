using TeamChat.Contexts.Presence.Domain;
using TeamChat.Shared.Events;
using TeamChat.Shared.Realtime;

namespace TeamChat.Contexts.Presence.Application;

/// <summary>
/// Reacts to connections opening and closing and publishes PresenceChanged (design 5.3, 5.5.1).
/// It never calls other contexts.
/// </summary>
public sealed class PresenceService(PresenceRoster roster, IEventBus eventBus, TimeProvider clock)
    : IEventHandler<ConnectionOpened>, IEventHandler<ConnectionClosed>
{
    public IReadOnlyList<string> OnlineNames => roster.OnlineNames;

    public async Task HandleAsync(ConnectionOpened domainEvent, CancellationToken cancellationToken)
    {
        var status = roster.Connect(domainEvent.DisplayName, domainEvent.ConnectionId);
        await PublishIfChanged(domainEvent.DisplayName, status, cancellationToken);
    }

    public async Task HandleAsync(ConnectionClosed domainEvent, CancellationToken cancellationToken)
    {
        var status = roster.Disconnect(domainEvent.DisplayName, domainEvent.ConnectionId);
        await PublishIfChanged(domainEvent.DisplayName, status, cancellationToken);
    }

    private Task PublishIfChanged(string displayName, PresenceStatus? status, CancellationToken cancellationToken) =>
        status is null
            ? Task.CompletedTask
            : eventBus.PublishAsync(new PresenceChanged(displayName, status.Value, roster.OnlineNames, clock.GetUtcNow()), cancellationToken);
}
