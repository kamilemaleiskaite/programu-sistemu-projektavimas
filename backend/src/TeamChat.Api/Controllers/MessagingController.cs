using Microsoft.AspNetCore.Mvc;
using TeamChat.Contexts.Messaging.Application;

namespace TeamChat.Api.Controllers;

/// <summary>REST endpoints of the Messaging context (openapi.yaml: Conversations, Messages).</summary>
[ApiController]
[Route("api/v1/conversations")]
public sealed class MessagingController(MessageService service) : ControllerBase
{
    public sealed record SendMessageRequest(Guid? ClientMessageId, string? DisplayName, string? Body);

    [HttpGet]
    public async Task<IActionResult> ListConversations(CancellationToken ct) =>
        Ok(new { items = await service.ListConversationsAsync(ct) });

    [HttpGet("{conversationId:long}/messages")]
    public async Task<ActionResult<MessagePage>> ListMessages(
        long conversationId,
        [FromQuery(Name = "before_seq")] long? beforeSeq,
        [FromQuery(Name = "after_seq")] long? afterSeq,
        [FromQuery(Name = "limit")] int? limit,
        CancellationToken ct) =>
        await service.ListAsync(conversationId, beforeSeq, afterSeq, limit, ct);

    [HttpPost("{conversationId:long}/messages")]
    public async Task<ActionResult<MessageDto>> SendMessage(long conversationId, SendMessageRequest request, CancellationToken ct)
    {
        var result = await service.SendAsync(
            new SendMessageCommand(conversationId, request.ClientMessageId ?? Guid.Empty, request.DisplayName, request.Body), ct);

        // 201 for a new message, 200 with the original when the client_message_id was already used (REL-03).
        return result.Created
            ? Created($"/api/v1/conversations/{conversationId}/messages/{result.Message.Id}", result.Message)
            : Ok(result.Message);
    }
}
