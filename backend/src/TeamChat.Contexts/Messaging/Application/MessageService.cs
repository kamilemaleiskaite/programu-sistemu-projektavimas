using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Shared.Errors;
using TeamChat.Shared.Events;

namespace TeamChat.Contexts.Messaging.Application;

/// <summary>Facade for the messaging use cases (design 5.6.2).</summary>
public sealed class MessageService(
    IConversationRepository conversations,
    IMessageRepository messages,
    IUnitOfWork unitOfWork,
    IEventBus eventBus,
    TimeProvider clock)
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    /// <summary>Checks the name a client joins the chat with (1-24 characters) and returns it trimmed.</summary>
    public static string ValidateDisplayName(string? displayName) => Message.ValidateDisplayName(displayName);

    public async Task<IReadOnlyList<ConversationDto>> ListConversationsAsync(CancellationToken cancellationToken)
    {
        var items = await conversations.ListAsync(cancellationToken);
        return items.Select(ConversationDto.From).ToList();
    }

    /// <summary>
    /// Sends a message (design 5.7.1): in one transaction lock the conversation, return the original
    /// message if this client_message_id was already used (REL-03), otherwise take the next seq and save.
    /// MessageSent is published only after the commit.
    /// </summary>
    public async Task<SendMessageResult> SendAsync(SendMessageCommand command, CancellationToken cancellationToken)
    {
        if (command.ClientMessageId == Guid.Empty)
            throw new ValidationException("client_message_id", "A client_message_id (UUID) is required.");

        var (message, created) = await unitOfWork.InTransactionAsync(async ct =>
        {
            var conversation = await conversations.GetForUpdateAsync(command.ConversationId, ct)
                ?? throw new NotFoundException("Conversation not found.");

            var existing = await messages.FindByClientMessageIdAsync(conversation.Id, command.ClientMessageId, ct);
            if (existing is not null)
                return (existing, false);

            var message = Message.Text(conversation, command.DisplayName!, command.ClientMessageId, command.Body!, clock.GetUtcNow());
            messages.Add(message);
            return (message, true);
        }, cancellationToken);

        // The transaction is committed here, so the message has its database id.
        if (created)
            await eventBus.PublishAsync(new MessageSent(message, clock.GetUtcNow()), cancellationToken);

        return new SendMessageResult(MessageDto.From(message), created);
    }

    public async Task<MessagePage> ListAsync(long conversationId, long? beforeSeq, long? afterSeq, int? limit, CancellationToken cancellationToken)
    {
        if (beforeSeq is not null && afterSeq is not null)
            throw new ValidationException("before_seq", "Give at most one of before_seq and after_seq.");
        var pageSize = limit ?? DefaultPageSize;
        if (pageSize is < 1 or > MaxPageSize)
            throw new ValidationException("limit", $"Use a value from 1 to {MaxPageSize}.");

        _ = await conversations.GetAsync(conversationId, cancellationToken)
            ?? throw new NotFoundException("Conversation not found.");

        // Fetch one extra row to know whether there is another page.
        var rows = afterSeq is not null
            ? await messages.ListAfterAsync(conversationId, afterSeq.Value, pageSize + 1, cancellationToken)
            : await messages.ListBeforeAsync(conversationId, beforeSeq, pageSize + 1, cancellationToken);

        var hasMore = rows.Count > pageSize;
        return new MessagePage(rows.Take(pageSize).Select(MessageDto.From).ToList(), hasMore);
    }
}
