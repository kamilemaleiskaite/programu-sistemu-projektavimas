using TeamChat.Contexts.Messaging.Application;
using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Shared.Errors;

namespace TeamChat.Tests;

public class MessageServiceTests
{
    private readonly FakeStore _store = new();
    private readonly RecordingEventBus _events = new();
    private readonly MessageService _service;

    public MessageServiceTests() =>
        _service = new MessageService(_store, _store, _store, _events, TimeProvider.System);

    private Task<SendMessageResult> Send(string body, Guid? id = null, string name = "Anna", long conversationId = Conversation.GeneralId) =>
        _service.SendAsync(new SendMessageCommand(conversationId, id ?? Guid.NewGuid(), name, body), CancellationToken.None);

    [Fact]
    public async Task Send_assigns_increasing_seq_in_server_order()
    {
        var first = await Send("one");
        var second = await Send("two");

        Assert.Equal(1, first.Message.Seq);
        Assert.Equal(2, second.Message.Seq);
        Assert.Equal(2, _store.Conversations[0].LastSeq);
    }

    [Fact]
    public async Task Send_publishes_MessageSent_after_commit_with_the_saved_id()
    {
        long? idSeenBySubscriber = null;
        _events.OnPublish = e =>
        {
            idSeenBySubscriber = ((MessageSent)e).Message.Id;
            return Task.CompletedTask;
        };

        var result = await Send("hello");

        Assert.True(result.Created);
        Assert.Equal(result.Message.Id, idSeenBySubscriber);
        Assert.NotEqual(0, result.Message.Id);
    }

    [Fact]
    public async Task Repeating_a_client_message_id_returns_the_original_and_creates_nothing()
    {
        var id = Guid.NewGuid();
        var original = await Send("hello", id);
        var retry = await Send("hello again", id);

        Assert.False(retry.Created);
        Assert.Equal(original.Message.Id, retry.Message.Id);
        Assert.Equal("hello", retry.Message.Body);
        Assert.Single(_store.Messages);
        Assert.Single(_events.Published);
    }

    [Theory]
    [InlineData("", "Anna", "body")]
    [InlineData("   ", "Anna", "body")]
    [InlineData("hi", "", "display_name")]
    [InlineData("hi", "a name that is far too long!", "display_name")]
    public async Task Invalid_input_is_rejected_with_the_field_name(string body, string name, string field)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => Send(body, name: name));

        Assert.Equal(ErrorCodes.ValidationFailed, error.Code);
        Assert.True(error.Details!.ContainsKey(field));
        Assert.Empty(_store.Messages);
        Assert.Equal(0, _store.Conversations[0].LastSeq);
    }

    [Fact]
    public async Task Body_longer_than_4000_characters_is_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Send(new string('x', 4001)));
    }

    [Fact]
    public async Task Sending_to_an_unknown_conversation_is_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Send("hi", conversationId: 999));
    }

    [Fact]
    public async Task History_is_newest_first_and_pages_with_before_seq()
    {
        for (var i = 1; i <= 5; i++)
            await Send($"m{i}");

        var page = await _service.ListAsync(Conversation.GeneralId, null, null, 2, CancellationToken.None);
        Assert.Equal([5L, 4L], page.Items.Select(m => m.Seq));
        Assert.True(page.HasMore);

        var older = await _service.ListAsync(Conversation.GeneralId, beforeSeq: 2, null, 2, CancellationToken.None);
        Assert.Equal([1L], older.Items.Select(m => m.Seq));
        Assert.False(older.HasMore);
    }

    [Fact]
    public async Task Catch_up_with_after_seq_is_oldest_first()
    {
        for (var i = 1; i <= 4; i++)
            await Send($"m{i}");

        var page = await _service.ListAsync(Conversation.GeneralId, null, afterSeq: 2, null, CancellationToken.None);

        Assert.Equal([3L, 4L], page.Items.Select(m => m.Seq));
        Assert.False(page.HasMore);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Limit_outside_1_to_100_is_rejected(int limit)
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.ListAsync(Conversation.GeneralId, null, null, limit, CancellationToken.None));
    }
}
