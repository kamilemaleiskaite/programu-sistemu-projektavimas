namespace TeamChat.Contexts.Identity.Domain;

/// <summary>
/// Defines the purposes for which a verification code can be issued.
/// </summary>
public enum VerificationCodePurpose
{
    /// <summary>Confirms a user's email address during registration.</summary>
    EmailVerification,
    /// <summary>Confirms a user's identity during password reset.</summary>
    PasswordReset
}