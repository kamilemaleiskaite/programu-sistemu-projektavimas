using TeamChat.Contexts.Identity.Application;

namespace TeamChat.Tests;

public class VerificationCodeGeneratorTests
{
    private readonly VerificationCodeGenerator _generator = new();

    [Fact]
    public void Generate_returns_six_digit_code()
    {
        var code = _generator.Generate();

        Assert.Equal(6, code.Length);
        Assert.All(code, character => Assert.True(char.IsDigit(character)));
    }

    [Fact]
    public void Hash_and_verify_work_correctly()
    {
        var code = "004821";

        var hash = _generator.Hash(code);

        Assert.NotEqual(code, hash);
        Assert.True(_generator.Verify(code, hash));
        Assert.False(_generator.Verify("123456", hash));
    }
}