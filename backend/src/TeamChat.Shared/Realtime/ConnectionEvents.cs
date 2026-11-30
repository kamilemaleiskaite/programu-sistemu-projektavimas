using TeamChat.Shared.Events;

namespace TeamChat.Shared.Realtime;

/// <summary>Published by the WebSocket gateway when a client connects (design 5.3).</summary>
public sealed record ConnectionOpened(Guid ConnectionId, string DisplayName, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Published by the WebSocket gateway when a connection closes.</summary>
public sealed record ConnectionClosed(Guid ConnectionId, string DisplayName, DateTimeOffset OccurredAt) : IDomainEvent;
