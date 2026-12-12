using System.Security.Cryptography;

namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Generates cryptographically secure six-digit verification codes
/// and hashes them before they are stored.
/// </summary>
public sealed class VerificationCodeGenerator
{
    /// <summary>
    /// Generates a random six-digit verification code.
    /// </summary>
    public string Generate()
    {
        return RandomNumberGenerator
            .GetInt32(0, 1_000_000)
            .ToString("D6");
    }

    /// <summary>
    /// Hashes a verification code using BCrypt.
    /// </summary>
    public string Hash(string code)
    {
        return BCrypt.Net.BCrypt.HashPassword(code);
    }

    /// <summary>
    /// Checks whether a verification code matches its stored hash.
    /// </summary>
    public bool Verify(string code, string codeHash)
    {
        return BCrypt.Net.BCrypt.Verify(code, codeHash);
    }
}