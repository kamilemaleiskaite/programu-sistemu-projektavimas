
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
}
