namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Validates passwords according to TeamChat security requirements.
/// Passwords must contain at least 8 characters,
/// one letter and one digit.
/// </summary>
public sealed class PasswordValidator
{
    /// <summary>
    /// Checks whether a password meets the minimum requirements.
    /// </summary>
    public bool IsValid(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return false;

        var hasLetter = password.Any(char.IsLetter);
        var hasDigit = password.Any(char.IsDigit);

        return hasLetter && hasDigit;
    }
}