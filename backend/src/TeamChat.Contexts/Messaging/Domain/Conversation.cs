namespace TeamChat.Contexts.Messaging.Domain;

public enum ConversationType
{
    Channel,
    Dm
}

/// <summary>
/// A channel or a DM (design 7.2). For now there is one public channel, "general".
/// <see cref="LastSeq"/> is the sequence number of the latest message.
/// </summary>
public class Conversation
{
    public const long GeneralId = 1;

    public long Id { get; private set; }
    public ConversationType Type { get; private set; }
    public string? Name { get; private set; }
    public string? Description { get; private set; }
    public long LastSeq { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Conversation() { }

    public static Conversation Channel(long id, string name, string? description, DateTimeOffset createdAt) => new()
    {
        Id = id,
        Type = ConversationType.Channel,
        Name = name,
        Description = description,
        LastSeq = 0,
        CreatedAt = createdAt
    };

    /// <summary>
    /// Gives the next message its seq (design 5.6.1). Must run inside the send transaction
    /// while the conversation row is locked, so every client sees the same order (REL-04).
    /// </summary>
    public long NextSeq() => ++LastSeq;
}
