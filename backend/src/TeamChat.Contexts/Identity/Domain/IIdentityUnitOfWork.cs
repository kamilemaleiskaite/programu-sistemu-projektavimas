namespace TeamChat.Contexts.Identity.Domain;

/// <summary>
/// Executes Identity operations inside a single database transaction.
/// </summary>
public interface IIdentityUnitOfWork
{
    Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken);
}