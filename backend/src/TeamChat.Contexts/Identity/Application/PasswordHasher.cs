namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Provides password hashing and verification using BCrypt.
/// Plain-text passwords are never stored in the database.
/// </summary>
public sealed class PasswordHasher
{
    /// <summary>
    /// Hashes a plain-text password using BCrypt.
    /// </summary>
    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    /// <summary>
    /// Checks whether a password matches its stored BCrypt hash.
    /// </summary>
    public bool Verify(string password, string passwordHash)
    {
        return BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }
}