
using TeamChat.Contexts.Identity.Domain;
using TeamChat.Shared.Errors;

namespace TeamChat.Contexts.Identity.Application;

/// <summary>
/// Handles registration of new TeamChat users.
/// Validates account details, hashes passwords and creates
/// email verification codes.
/// </summary>
public sealed class RegistrationService(
    IUserRepository users,
    IVerificationCodeRepository verificationCodes,
    IIdentityUnitOfWork unitOfWork,
    EmailValidator emailValidator,
    PasswordValidator passwordValidator,
    PasswordHasher passwordHasher,
    VerificationCodeGenerator codeGenerator,
    IEmailSender emailSender)
{
    public async Task RegisterAsync(
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        if (!emailValidator.IsValid(command.Email))
            throw new ValidationException("email", "Invalid email address.");

        if (!passwordValidator.IsValid(command.Password))
            throw new ValidationException(
                "password",
                "Password must contain at least 8 characters, one letter and one digit.");

        var normalizedEmail = emailValidator.Normalize(command.Email);

        var existingUser = await users.FindByNormalizedEmailAsync(
            normalizedEmail,
            cancellationToken);

        if (existingUser is not null)
            throw new ValidationException("email", "This email is already registered.");

        var now = DateTimeOffset.UtcNow;
        var passwordHash = passwordHasher.Hash(command.Password);

        var user = User.Create(
            command.Email.Trim(),
            normalizedEmail,
            passwordHash,
            now);

        var code = codeGenerator.Generate();
        var codeHash = codeGenerator.Hash(code);

        await unitOfWork.InTransactionAsync(ct =>
        {
            users.Add(user);

            var verificationCode = VerificationCode.Create(
                user.Id,
                VerificationCodePurpose.EmailVerification,
                codeHash,
                now);

            verificationCodes.Add(verificationCode);

            return Task.FromResult(true);
        }, cancellationToken);

        await emailSender.SendVerificationCodeAsync(
            user.Email,
            code,
            VerificationCodePurpose.EmailVerification,
            cancellationToken);
    }

    /// <summary>
    /// Generates and sends a new email verification code
    /// to an existing unverified user.
    /// </summary>
    public async Task ResendVerificationCodeAsync(
        string email,
        CancellationToken cancellationToken)
    {
        if (!emailValidator.IsValid(email))
            throw new ValidationException("email", "Invalid email address.");

        var normalizedEmail = emailValidator.Normalize(email);

        var user = await users.FindByNormalizedEmailAsync(
            normalizedEmail,
            cancellationToken);

        if (user is null)
            throw new ValidationException("email", "No account exists with this email.");

        if (user.IsEmailVerified)
            throw new ValidationException("email", "This email is already verified.");

        var now = DateTimeOffset.UtcNow;

        var previousCode = await verificationCodes.FindLatestAsync(
            user.Id,
            VerificationCodePurpose.EmailVerification,
            cancellationToken);

        if (previousCode is not null && !previousCode.CanResend(now))
            throw new ValidationException(
                "email",
                "Please wait 60 seconds before requesting another code.");

        var code = codeGenerator.Generate();
        var codeHash = codeGenerator.Hash(code);

        await unitOfWork.InTransactionAsync(ct =>
        {
            previousCode?.MarkAsUsed(now);

            var newCode = VerificationCode.Create(
                user.Id,
                VerificationCodePurpose.EmailVerification,
                codeHash,
                now);

            verificationCodes.Add(newCode);

            return Task.FromResult(true);
        }, cancellationToken);

        await emailSender.SendVerificationCodeAsync(
            user.Email,
            code,
            VerificationCodePurpose.EmailVerification,
            cancellationToken);
    }
    
    
    /// <summary>
    /// Verifies a user's email address using the six-digit code.
    /// </summary>
    public async Task VerifyEmailAsync(
        string email,
        string code,
        CancellationToken cancellationToken)
    {
        if (!emailValidator.IsValid(email))
            throw new ValidationException("email", "Invalid email address.");

        if (string.IsNullOrWhiteSpace(code) ||
            code.Length != 6 ||
            !code.All(char.IsDigit))
        {
            throw new ValidationException("code", "Enter a valid six-digit code.");
        }

        var normalizedEmail = emailValidator.Normalize(email);

        var user = await users.FindByNormalizedEmailAsync(
            normalizedEmail,
            cancellationToken);

        if (user is null)
            throw new ValidationException("email", "Account not found.");

        if (user.IsEmailVerified)
            throw new ValidationException("email", "This email is already verified.");

        var verificationCode = await verificationCodes.FindLatestAsync(
            user.Id,
            VerificationCodePurpose.EmailVerification,
            cancellationToken);

        if (verificationCode is null)
            throw new ValidationException("code", "Verification code not found.");

        if (verificationCode.IsUsed)
            throw new ValidationException("code", "This code has already been used.");

        if (verificationCode.IsExpired(DateTimeOffset.UtcNow))
            throw new ValidationException("code", "Verification code has expired.");

        if (verificationCode.HasTooManyAttempts)
            throw new ValidationException("code", "Too many incorrect attempts. Request a new code.");

        if (!codeGenerator.Verify(code, verificationCode.CodeHash))
        {
            await unitOfWork.InTransactionAsync(ct =>
            {
                verificationCode.RecordFailedAttempt();
                return Task.FromResult(true);
            }, cancellationToken);

            throw new ValidationException("code", "Incorrect verification code.");
        }

        var now = DateTimeOffset.UtcNow;

        await unitOfWork.InTransactionAsync(ct =>
        {
            verificationCode.MarkAsUsed(now);
            user.VerifyEmail(now);

            return Task.FromResult(true);
        }, cancellationToken);
    }

}
