using TeamChat.Shared.Events;

namespace TeamChat.Contexts.Messaging.Domain;

/// <summary>Published by Messaging after a new message is committed (design 5.7.1).</summary>
public sealed record MessageSent(Message Message, DateTimeOffset OccurredAt) : IDomainEvent;
