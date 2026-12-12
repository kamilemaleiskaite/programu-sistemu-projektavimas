
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKit;
using TeamChat.Contexts.Identity.Application;
using TeamChat.Contexts.Identity.Domain;

namespace TeamChat.Infrastructure.Email;

/// <summary>
/// Sends verification and password reset emails using an SMTP server.
/// </summary>
public sealed class SmtpEmailSender(
    IOptions<EmailSettings> options) : IEmailSender
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendVerificationCodeAsync(
        string email,
        string code,
        VerificationCodePurpose purpose,
        CancellationToken cancellationToken)
    {
        var subject = purpose == VerificationCodePurpose.EmailVerification
            ? "Verify your TeamChat account"
            : "Reset your TeamChat password";

        var messageText = purpose == VerificationCodePurpose.EmailVerification
            ? $"Your TeamChat verification code is: {code}"
            : $"Your TeamChat password reset code is: {code}";

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _settings.SenderName,
            _settings.SenderEmail));

        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = subject;

        message.Body = new TextPart("plain")
        {
            Text = $"""
                    Hello,

                    {messageText}

                    This code expires in 10 minutes.
                    If you did not request this, you can ignore this email.

                    TeamChat
                    """
        };

        using var client = new SmtpClient();
        client.CheckCertificateRevocation = false;

        await client.ConnectAsync(
            _settings.Host,
            _settings.Port,
            SecureSocketOptions.StartTls,
            cancellationToken);

        await client.AuthenticateAsync(
            _settings.Username,
            _settings.Password,
            cancellationToken);

        await ((IMailTransport)client).SendAsync(
            message,
            cancellationToken);

        await client.DisconnectAsync(true, cancellationToken);
    }
}
