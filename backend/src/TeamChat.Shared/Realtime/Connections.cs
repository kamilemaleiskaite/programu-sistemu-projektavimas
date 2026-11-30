namespace TeamChat.Shared.Realtime;

/// <summary>One open WebSocket of a client, as seen by the rest of the server.</summary>
public interface IClientConnection
{
    Guid Id { get; }
    string DisplayName { get; }
    Task SendAsync(string json, CancellationToken cancellationToken);
}

/// <summary>
/// The open connections. The WebSocket gateway (api) adds and removes them;
/// the RealtimeBroadcaster (infrastructure) pushes events to them.
/// </summary>
public interface IConnectionRegistry
{
    void Add(IClientConnection connection);
    void Remove(Guid connectionId);
    IReadOnlyCollection<IClientConnection> All { get; }
}
