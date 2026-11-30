using TeamChat.Shared.Events;

namespace TeamChat.Contexts.Presence.Domain;

public enum PresenceStatus
{
    Online,
    Offline
}

/// <summary>Published on every presence transition (design 5.5.1).</summary>
public sealed record PresenceChanged(
    string DisplayName,
    PresenceStatus Status,
    IReadOnlyList<string> OnlineNames,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>
/// Who is online, kept only in memory (design section 7: presence is not stored).
/// A person may have several tabs open, so they go ONLINE with the first connection
/// and OFFLINE when the last one closes.
/// </summary>
public sealed class PresenceRoster
{
    private readonly Dictionary<string, HashSet<Guid>> _connectionsByName = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    /// <returns>The new status if it changed, otherwise null.</returns>
    public PresenceStatus? Connect(string displayName, Guid connectionId)
    {
        lock (_lock)
        {
            if (!_connectionsByName.TryGetValue(displayName, out var connections))
                _connectionsByName[displayName] = connections = [];
            connections.Add(connectionId);
            return connections.Count == 1 ? PresenceStatus.Online : null;
        }
    }

    /// <returns>The new status if it changed, otherwise null.</returns>
    public PresenceStatus? Disconnect(string displayName, Guid connectionId)
    {
        lock (_lock)
        {
            if (!_connectionsByName.TryGetValue(displayName, out var connections) || !connections.Remove(connectionId))
                return null;
            if (connections.Count > 0)
                return null;
            _connectionsByName.Remove(displayName);
            return PresenceStatus.Offline;
        }
    }

    public IReadOnlyList<string> OnlineNames
    {
        get
        {
            lock (_lock)
                return _connectionsByName.Keys.Order(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
