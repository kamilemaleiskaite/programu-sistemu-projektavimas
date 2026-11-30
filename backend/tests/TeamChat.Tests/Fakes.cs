using System.Reflection;
using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Shared.Events;

namespace TeamChat.Tests;

/// <summary>In-memory implementations of the ports, so the application services run without a database.</summary>
internal sealed class FakeStore : IConversationRepository, IMessageRepository, IUnitOfWork
{
    private static readonly PropertyInfo MessageId = typeof(Message).GetProperty(nameof(Message.Id))!;
    public List<Conversation> Conversations { get; } = [Conversation.Channel(Conversation.GeneralId, "general", null, DateTimeOffset.UnixEpoch)];
    public List<Message> Messages { get; } = [];
    private readonly List<Message> _pending = [];

    public Task<IReadOnlyList<Conversation>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Conversation>>(Conversations);

    public Task<Conversation?> GetAsync(long id, CancellationToken cancellationToken) =>
        Task.FromResult(Conversations.SingleOrDefault(c => c.Id == id));

    public Task<Conversation?> GetForUpdateAsync(long id, CancellationToken cancellationToken) => GetAsync(id, cancellationToken);

    public Task<Message?> FindByClientMessageIdAsync(long conversationId, Guid clientMessageId, CancellationToken cancellationToken) =>
        Task.FromResult(Messages.SingleOrDefault(m => m.ConversationId == conversationId && m.ClientMessageId == clientMessageId));

    public void Add(Message message) => _pending.Add(message);

    public Task<IReadOnlyList<Message>> ListBeforeAsync(long conversationId, long? beforeSeq, int limit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Message>>(Messages
            .Where(m => m.ConversationId == conversationId && (beforeSeq == null || m.Seq < beforeSeq))
            .OrderByDescending(m => m.Seq).Take(limit).ToList());

    public Task<IReadOnlyList<Message>> ListAfterAsync(long conversationId, long afterSeq, int limit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Message>>(Messages
            .Where(m => m.ConversationId == conversationId && m.Seq > afterSeq)
            .OrderBy(m => m.Seq).Take(limit).ToList());

    /// <summary>Like the real unit of work: pending rows get an id only when the work succeeds ("commit").</summary>
    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        _pending.Clear();
        var result = await work(cancellationToken);
        foreach (var message in _pending)
        {
            MessageId.SetValue(message, Messages.Count + 1L);
            Messages.Add(message);
        }
        _pending.Clear();
        return result;
    }
}

internal sealed class RecordingEventBus : IEventBus
{
    public List<IDomainEvent> Published { get; } = [];
    public Func<IDomainEvent, Task>? OnPublish { get; set; }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : IDomainEvent
    {
        Published.Add(domainEvent);
        if (OnPublish is not null)
            await OnPublish(domainEvent);
    }
}
