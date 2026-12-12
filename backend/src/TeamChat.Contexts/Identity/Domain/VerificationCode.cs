namespace TeamChat.Contexts.Identity.Domain;

/// <summary>
/// Represents a one-time verification code associated with a user.
/// Supports email verification and password reset with expiration
/// and failed-attempt tracking.
/// </summary>
public sealed class VerificationCode
public sealed class VerificationCode
{
    private VerificationCode() { } 
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public VerificationCodePurpose Purpose { get; private set; }
    public string CodeHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset LastSentAt { get; private set; }
    public int FailedAttempts { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public static VerificationCode Create(
        Guid userId,
        VerificationCodePurpose purpose,
        string codeHash,
        DateTimeOffset now)
    {
        return new VerificationCode
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Purpose = purpose,
            CodeHash = codeHash,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(10),
            LastSentAt = now,
            FailedAttempts = 0
        };
    }

    public bool IsExpired(DateTimeOffset now) =>
        now >= ExpiresAt;
    public bool IsUsed => UsedAt != null;
    public bool HasTooManyAttempts => FailedAttempts >= 5;
    public bool CanResend(DateTimeOffset now) =>
        now >= LastSentAt.AddSeconds(60);
    public void RecordFailedAttempt()
    {
        FailedAttempts++;
    }
    public void MarkAsUsed(DateTimeOffset now)
    {
        UsedAt = now;
    }
}