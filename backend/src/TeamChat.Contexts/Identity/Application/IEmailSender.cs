using TeamChat.Contexts.Identity.Domain;

namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Defines operations for sending account-related emails.
/// Implementations are provided by the infrastructure layer.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Sends a verification code for email confirmation or password reset.
    /// </summary>
    Task SendVerificationCodeAsync(
        string email,
        string code,
        VerificationCodePurpose purpose,
        CancellationToken cancellationToken);
}