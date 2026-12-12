using TeamChat.Contexts.Identity.Application;

namespace TeamChat.Tests;

public class PasswordValidatorTests
{
    private readonly PasswordValidator _validator = new();

    [Theory]
    [InlineData("hello123", true)]
    [InlineData("Hello2026", true)]
    [InlineData("password", false)]
    [InlineData("12345678", false)]
    [InlineData("abc123", false)]
    [InlineData("", false)]
    [InlineData("        ", false)]
    public void IsValid_returns_expected_result(string password, bool expected)
    {
        Assert.Equal(expected, _validator.IsValid(password));
    }
}