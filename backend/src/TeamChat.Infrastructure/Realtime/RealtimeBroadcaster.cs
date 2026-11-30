using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TeamChat.Contexts.Messaging.Application;
using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Contexts.Presence.Domain;
using TeamChat.Shared.Events;
using TeamChat.Shared.Json;
using TeamChat.Shared.Realtime;

namespace TeamChat.Infrastructure.Realtime;

internal sealed class ConnectionRegistry : IConnectionRegistry
{
    private readonly ConcurrentDictionary<Guid, IClientConnection> _connections = new();

    public void Add(IClientConnection connection) => _connections[connection.Id] = connection;
    public void Remove(Guid connectionId) => _connections.TryRemove(connectionId, out _);
    public IReadOnlyCollection<IClientConnection> All => _connections.Values.ToList();
}

/// <summary>
/// Real-time fan-out (design 5.3): not a context, but a subscriber that turns domain events into
/// WebSocket frames <c>{"type", "ts", "payload"}</c>. Everyone is in the single "general" room for now,
/// so every connection receives every event.
/// </summary>
internal sealed class RealtimeBroadcaster(IConnectionRegistry registry, ILogger<RealtimeBroadcaster> logger)
    : IEventHandler<MessageSent>, IEventHandler<PresenceChanged>
{
    public Task HandleAsync(MessageSent domainEvent, CancellationToken cancellationToken) =>
        BroadcastAsync("message.created", new { message = MessageDto.From(domainEvent.Message) }, domainEvent.OccurredAt);

    public async Task HandleAsync(PresenceChanged domainEvent, CancellationToken cancellationToken)
    {
        var type = domainEvent.Status == PresenceStatus.Online ? "member.joined" : "member.left";
        await BroadcastAsync(type, new
        {
            conversation_id = Conversation.GeneralId,
            user = new SenderDto(domainEvent.DisplayName)
        }, domainEvent.OccurredAt);
        await BroadcastAsync("presence.snapshot", new { online = domainEvent.OnlineNames }, domainEvent.OccurredAt);
    }

    public static string Frame(string type, object payload, DateTimeOffset ts) =>
        JsonSerializer.Serialize(new { type, ts, payload }, TeamChatJson.Options);

    private async Task BroadcastAsync(string type, object payload, DateTimeOffset ts)
    {
        var json = Frame(type, payload, ts);
        foreach (var connection in registry.All)
        {
            try
            {
                // Sending must not wait on the client that triggered the event.
                await connection.SendAsync(json, CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "Could not deliver {Type} to connection {Id}", type, connection.Id);
            }
        }
    }
}
