using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TeamChat.Shared.Events;

namespace TeamChat.Infrastructure.Events;

/// <summary>
/// In-process EventBus (design 5.1 point 4). Each subscriber runs independently: one failing
/// subscriber is logged and does not stop the others or undo the publisher's committed change.
/// Can later be replaced by a broker (e.g. Redis pub/sub) behind the same port.
/// </summary>
internal sealed class InMemoryEventBus(IServiceProvider services, ILogger<InMemoryEventBus> logger) : IEventBus
{
    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent
    {
        foreach (var handler in services.GetServices<IEventHandler<TEvent>>())
        {
            try
            {
                await handler.HandleAsync(domainEvent, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Subscriber {Handler} failed for {Event}", handler.GetType().Name, typeof(TEvent).Name);
            }
        }
    }
}
