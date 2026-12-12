namespace TeamChat.Contexts.Identity.Domain;

/// <summary>
/// Represents a registered TeamChat user.
/// Stores account information, password hash and email verification status.
/// </summary>
public sealed class User
public sealed class User
{
    private User() { }
    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string NormalizedEmail { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public bool IsEmailVerified { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    
    /// <summary>
    /// Creates a new user account with an unverified email address.
    /// </summary>
    public static User Create(
        string email,
        string normalizedEmail,
        string passwordHash,
        DateTimeOffset now)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = normalizedEmail,
            PasswordHash = passwordHash,
            IsEmailVerified = false,
            CreatedAt = now
        };
    }
    
    /// <summary>
    /// Marks the user's email address as verified.
    /// </summary>
    public void VerifyEmail(DateTimeOffset now)
    {
        IsEmailVerified = true;
        UpdatedAt = now;
    }
    
    /// <summary>
    /// Replaces the user's password hash.
    /// </summary>
    public void ChangePassword(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        UpdatedAt = now;
    }
}