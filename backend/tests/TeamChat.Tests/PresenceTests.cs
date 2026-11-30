using TeamChat.Contexts.Presence.Application;
using TeamChat.Contexts.Presence.Domain;
using TeamChat.Shared.Realtime;

namespace TeamChat.Tests;

public class PresenceTests
{
    private readonly RecordingEventBus _events = new();
    private readonly PresenceService _service;

    public PresenceTests() => _service = new PresenceService(new PresenceRoster(), _events, TimeProvider.System);

    private Task Open(Guid id, string name) => _service.HandleAsync(new ConnectionOpened(id, name, DateTimeOffset.UtcNow), CancellationToken.None);
    private Task Close(Guid id, string name) => _service.HandleAsync(new ConnectionClosed(id, name, DateTimeOffset.UtcNow), CancellationToken.None);

    [Fact]
    public async Task First_connection_goes_online_and_last_one_goes_offline()
    {
        var tab1 = Guid.NewGuid();
        var tab2 = Guid.NewGuid();

        await Open(tab1, "Anna");
        await Open(tab2, "Anna");   // second tab: no new event
        await Close(tab1, "Anna");  // one tab still open: no event
        await Close(tab2, "Anna");

        var changes = _events.Published.Cast<PresenceChanged>().ToList();
        Assert.Equal([PresenceStatus.Online, PresenceStatus.Offline], changes.Select(c => c.Status));
        Assert.Empty(_service.OnlineNames);
    }

    [Fact]
    public async Task Online_names_are_listed_alphabetically()
    {
        await Open(Guid.NewGuid(), "lukas");
        await Open(Guid.NewGuid(), "Anna");

        Assert.Equal(["Anna", "lukas"], _service.OnlineNames);
        Assert.Equal(["Anna", "lukas"], ((PresenceChanged)_events.Published[^1]).OnlineNames);
    }

    [Fact]
    public async Task Closing_an_unknown_connection_changes_nothing()
    {
        await Close(Guid.NewGuid(), "Ghost");

        Assert.Empty(_events.Published);
    }
}
