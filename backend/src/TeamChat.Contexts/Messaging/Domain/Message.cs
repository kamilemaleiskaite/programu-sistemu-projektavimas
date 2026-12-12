using TeamChat.Shared.Errors;

namespace TeamChat.Contexts.Messaging.Domain;

public enum MessageType
{
    Text,
    System
}

/// <summary>
/// One entry in a conversation (design 7.2). There are no accounts yet, so the sender is
/// identified only by the display name they joined with.
/// </summary>
public class Message
{
    public const int MaxBodyLength = 4000;
    public const int MaxDisplayNameLength = 24;

    public long Id { get; private set; }
    public long ConversationId { get; private set; }
    public string? SenderName { get; private set; }
    public Guid ClientMessageId { get; private set; }
    public long Seq { get; private set; }
    public MessageType Type { get; private set; }
    public string? Body { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Message() { }

    /// <summary>Creates a text message and takes the next seq from the conversation.</summary>
    public static Message Text(Conversation conversation, string senderName, Guid clientMessageId, string body, DateTimeOffset now)
    {
        // Validate everything before taking a seq, so a rejected message never uses up a number.
        var validName = ValidateDisplayName(senderName);
        var validBody = ValidateBody(body);
        return new Message
        {
            ConversationId = conversation.Id,
            SenderName = validName,
            ClientMessageId = clientMessageId,
            Seq = conversation.NextSeq(),
            Type = MessageType.Text,
            Body = validBody,
            CreatedAt = now
        };
    }

    public static string ValidateDisplayName(string? name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length is 0 or > MaxDisplayNameLength)
            throw new ValidationException("display_name", $"Use 1 to {MaxDisplayNameLength} characters.");
        return trimmed;
    }

    private static string ValidateBody(string? body)
    {
        var trimmed = body?.Trim() ?? "";
        if (trimmed.Length == 0)
            throw new ValidationException("body", "A message cannot be empty.");
        if (trimmed.Length > MaxBodyLength)
            throw new ValidationException("body", $"Use at most {MaxBodyLength} characters.");
        return trimmed;
    }
}
