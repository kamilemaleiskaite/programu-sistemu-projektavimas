using TeamChat.Contexts.Identity.Domain;

namespace TeamChat.Contexts.Identity.Domain;

/// <summary>
/// Provides database access to users and verification codes.
/// Implemented in the Infrastructure layer.
/// </summary>
public interface IUserRepository
{
    /// <summary>Finds a user by their normalized email address.</summary>
    Task<User?> FindByNormalizedEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken);

    /// <summary>Finds a user by their unique identifier.</summary>
    Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Adds a new user to the database context.</summary>
    void Add(User user);
}

/// <summary>
/// Provides database access to one-time verification codes.
/// </summary>
public interface IVerificationCodeRepository
{
    /// <summary>
    /// Finds the latest unused verification code for a user and purpose.
    /// The returned entity is tracked so it can be updated.
    /// </summary>
    Task<VerificationCode?> FindLatestAsync(
        Guid userId,
        VerificationCodePurpose purpose,
        CancellationToken cancellationToken);

    /// <summary>Adds a new verification code to the database context.</summary>
    void Add(VerificationCode verificationCode);
}