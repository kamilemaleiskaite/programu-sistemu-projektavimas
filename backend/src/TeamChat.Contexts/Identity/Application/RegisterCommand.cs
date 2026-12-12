namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Contains the information required to register a new TeamChat user.
/// </summary>
public sealed record RegisterCommand(
    string Email,
    string Password);