using TeamChat.Contexts.Messaging.Domain;

namespace TeamChat.Contexts.Messaging.Application;

// DTOs returned by the API (design 5.4.1: api never exposes domain entities).
// The API serialises them in snake_case, matching openapi.yaml.

public sealed record SenderDto(string DisplayName);

public sealed record MessageDto(
    long Id,
    long ConversationId,
    SenderDto? Sender,
    Guid ClientMessageId,
    long Seq,
    string Type,
    string? Body,
    DateTimeOffset CreatedAt)
{
    public static MessageDto From(Message message) => new(
        message.Id,
        message.ConversationId,
        message.SenderName is null ? null : new SenderDto(message.SenderName),
        message.ClientMessageId,
        message.Seq,
        message.Type.ToString().ToUpperInvariant(),
        message.Body,
        message.CreatedAt);
}

public sealed record MessagePage(IReadOnlyList<MessageDto> Items, bool HasMore);

public sealed record ConversationDto(
    long Id,
    string Type,
    string? Name,
    string? Description,
    long LastSeq,
    DateTimeOffset CreatedAt)
{
    public static ConversationDto From(Conversation conversation) => new(
        conversation.Id,
        conversation.Type.ToString().ToUpperInvariant(),
        conversation.Name,
        conversation.Description,
        conversation.LastSeq,
        conversation.CreatedAt);
}

public sealed record SendMessageCommand(long ConversationId, Guid ClientMessageId, string? DisplayName, string? Body);

/// <summary><paramref name="Created"/> is false when the client_message_id was already used (REL-03).</summary>
public sealed record SendMessageResult(MessageDto Message, bool Created);
