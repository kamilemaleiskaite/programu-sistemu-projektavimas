using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using TeamChat.Contexts.Messaging.Application;
using TeamChat.Contexts.Presence.Application;
using TeamChat.Shared.Errors;
using TeamChat.Shared.Events;
using TeamChat.Shared.Json;
using TeamChat.Shared.Realtime;

namespace TeamChat.Api.Realtime;

/// <summary>
/// The WebSocket gateway (design 5.2, 5.3). One socket per browser tab at <c>/ws?display_name=...</c>.
/// The socket only carries server-to-client events and heartbeats; messages are sent over REST.
/// Publishes ConnectionOpened / ConnectionClosed, which Presence reacts to.
/// </summary>
public static class WebSocketGateway
{
    private const int MaxFrameBytes = 4096;
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);

    public static void MapWebSocketGateway(this WebApplication app) => app.Map("/ws", HandleAsync);

    private static async Task HandleAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        string displayName;
        try
        {
            displayName = MessageService.ValidateDisplayName(context.Request.Query["display_name"]);
        }
        catch (AppException error)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = error.Code, message = error.Message, details = error.Details });
            return;
        }

        var services = context.RequestServices;
        var registry = services.GetRequiredService<IConnectionRegistry>();
        var eventBus = services.GetRequiredService<IEventBus>();
        var presence = services.GetRequiredService<PresenceService>();
        var clock = services.GetRequiredService<TimeProvider>();

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var connection = new WebSocketClientConnection(socket, displayName);
        registry.Add(connection);

        try
        {
            await eventBus.PublishAsync(new ConnectionOpened(connection.Id, displayName, clock.GetUtcNow()));
            await connection.SendEventAsync("presence.snapshot", new { online = presence.OnlineNames }, clock.GetUtcNow());
            await ReceiveLoopAsync(connection, socket, clock, context.RequestAborted);
        }
        catch (Exception exception) when (exception is OperationCanceledException or WebSocketException)
        {
            // Client went away or stayed silent for longer than the idle timeout.
        }
        finally
        {
            registry.Remove(connection.Id);
            await eventBus.PublishAsync(new ConnectionClosed(connection.Id, displayName, clock.GetUtcNow()));
            await connection.CloseAsync();
        }
    }

    /// <summary>
    /// Clients send <c>presence.heartbeat</c> every 25 s; a connection silent for 60 s is closed.
    /// Unknown or malformed frames get an <c>error</c> frame and the connection stays open.
    /// </summary>
    private static async Task ReceiveLoopAsync(WebSocketClientConnection connection, WebSocket socket, TimeProvider clock, CancellationToken aborted)
    {
        while (socket.State == WebSocketState.Open)
        {
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(aborted);
            idle.CancelAfter(IdleTimeout);

            var frame = await ReceiveTextAsync(socket, idle.Token);
            if (frame is null)
                return;

            var type = ReadType(frame);
            if (type == "presence.heartbeat")
                continue;

            await connection.SendEventAsync("error", new
            {
                code = ErrorCodes.ValidationFailed,
                message = type is null ? "Malformed JSON frame." : $"Unknown WebSocket event '{type}'."
            }, clock.GetUtcNow());
        }
    }

    private static string? ReadType(string frame)
    {
        try
        {
            using var document = JsonDocument.Parse(frame);
            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty("type", out var type)
                   && type.ValueKind == JsonValueKind.String
                ? type.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<string?> ReceiveTextAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[1024];
        using var message = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
                return null;
            if (result.MessageType != WebSocketMessageType.Text || message.Length + result.Count > MaxFrameBytes)
                return null;

            message.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
                return Encoding.UTF8.GetString(message.ToArray());
        }
    }

    private sealed class WebSocketClientConnection(WebSocket socket, string displayName) : IClientConnection
    {
        private readonly SemaphoreSlim _sendLock = new(1, 1);

        public Guid Id { get; } = Guid.NewGuid();
        public string DisplayName { get; } = displayName;

        public Task SendEventAsync(string type, object payload, DateTimeOffset ts) =>
            SendAsync(JsonSerializer.Serialize(new { type, ts, payload }, TeamChatJson.Options), CancellationToken.None);

        public async Task SendAsync(string json, CancellationToken cancellationToken)
        {
            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                if (socket.State == WebSocketState.Open)
                    await socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, cancellationToken);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public async Task CloseAsync()
        {
            await _sendLock.WaitAsync();
            try
            {
                if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Disconnected", CancellationToken.None);
            }
            catch (WebSocketException)
            {
            }
            finally
            {
                _sendLock.Release();
            }
        }
    }
}
