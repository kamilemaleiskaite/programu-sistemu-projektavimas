
using Microsoft.AspNetCore.Mvc;
using TeamChat.Contexts.Identity.Application;

namespace TeamChat.Api.Controllers;

/// <summary>
/// REST endpoints for user registration and account authentication.
/// </summary>
[ApiController]
[Route("api/v1/identity")]
public sealed class IdentityController(RegistrationService registrationService)
    : ControllerBase
{
    public sealed record RegisterRequest(
        string? Email,
        string? Password);
    
    public sealed record VerifyEmailRequest(
        string? Email,
        string? Code);

    public sealed record ResendVerificationRequest(string? Email);

    /// <summary>
    /// Registers a new user and sends an email verification code.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new TeamChat.Shared.Errors.ValidationException(
                "email",
                "Email is required.");

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new TeamChat.Shared.Errors.ValidationException(
                "password",
                "Password is required.");

        await registrationService.RegisterAsync(
            new RegisterCommand(request.Email, request.Password),
            cancellationToken);

        return Accepted(new
        {
            message = "Registration successful. Please check your email for the verification code."
        });
    }

    /// <summary>
    /// Sends a new verification code to an existing unverified user.
    /// </summary>
    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(
        ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new TeamChat.Shared.Errors.ValidationException(
                "email",
                "Email is required.");

        await registrationService.ResendVerificationCodeAsync(
            request.Email,
            cancellationToken);

        return Accepted(new
        {
            message = "A new verification code has been sent to your email."
        });
    }
    
    /// <summary>
    /// Verifies a user's email address using the six-digit code.
    /// </summary>
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(
        VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new TeamChat.Shared.Errors.ValidationException(
                "email",
                "Email is required.");

        if (string.IsNullOrWhiteSpace(request.Code))
            throw new TeamChat.Shared.Errors.ValidationException(
                "code",
                "Verification code is required.");

        await registrationService.VerifyEmailAsync(
            request.Email,
            request.Code,
            cancellationToken);

        return Ok(new
        {
            message = "Email successfully verified."
        });
    }
}
