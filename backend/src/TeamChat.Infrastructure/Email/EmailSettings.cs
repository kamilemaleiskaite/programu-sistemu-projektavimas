namespace TeamChat.Infrastructure.Email;

/// <summary>
/// Contains the SMTP settings required to send emails.
/// Values are loaded from application configuration.
/// </summary>
public sealed class EmailSettings
{
    public const string SectionName = "Email";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string SenderName { get; set; } = "TeamChat";

    public string SenderEmail { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}