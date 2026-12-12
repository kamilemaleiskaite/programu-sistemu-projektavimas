namespace TeamChat.Contexts.Messaging.Domain;

/// <summary>Repository per aggregate (design 5.5). Implemented in infrastructure.</summary>
public interface IConversationRepository
{
    Task<IReadOnlyList<Conversation>> ListAsync(CancellationToken cancellationToken);
    Task<Conversation?> GetAsync(long id, CancellationToken cancellationToken);

    /// <summary>Loads the conversation and locks its row until the transaction ends.</summary>
    Task<Conversation?> GetForUpdateAsync(long id, CancellationToken cancellationToken);
}

public interface IMessageRepository
{
    Task<Message?> FindByClientMessageIdAsync(long conversationId, Guid clientMessageId, CancellationToken cancellationToken);
    void Add(Message message);

    /// <summary>Messages with seq &lt; <paramref name="beforeSeq"/>, newest first.</summary>
    Task<IReadOnlyList<Message>> ListBeforeAsync(long conversationId, long? beforeSeq, int limit, CancellationToken cancellationToken);

    /// <summary>Messages with seq &gt; <paramref name="afterSeq"/>, oldest first (catch-up, REL-05).</summary>
    Task<IReadOnlyList<Message>> ListAfterAsync(long conversationId, long afterSeq, int limit, CancellationToken cancellationToken);
}

/// <summary>Runs a use case in one database transaction (design 5.6.2).</summary>
public interface IUnitOfWork
{
    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken);
}
