namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Validates and normalizes email addresses used for TeamChat accounts.
/// </summary>
public sealed class EmailValidator
{
    /// <summary>
    /// Checks whether an email address has a valid basic format.
    /// </summary>
    public bool IsValid(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            var address = new System.Net.Mail.MailAddress(email);

            return address.Address == email.Trim()
                   && email.Length <= 254;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// Normalizes an email address for case-insensitive lookup.
    /// </summary>
    public string Normalize(string email)
    {
        return email.Trim().ToUpperInvariant();
    }
}