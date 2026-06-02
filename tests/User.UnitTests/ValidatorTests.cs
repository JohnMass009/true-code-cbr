using FluentAssertions;
using User.Application.Commands.Login;
using User.Application.Commands.RegisterUser;

namespace User.UnitTests;

public class RegisterUserValidatorTests
{
    private readonly RegisterUserValidator _validator = new();

    [Theory]
    [InlineData("alice", "secret123", true)]
    [InlineData("ab", "secret123", false)]            // name too short (<3)
    [InlineData("al ice", "secret123", false)]        // space breaks regex
    [InlineData("alice!", "secret123", false)]        // punctuation breaks regex
    [InlineData("alice", "short", false)]             // password < 8
    [InlineData("", "secret123", false)]              // empty name
    public void RegisterUserValidator_Cases(string name, string password, bool expectedValid)
    {
        var result = _validator.Validate(new RegisterUserCommand(name, password));
        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void RegisterUserValidator_NameTooLong_Fails()
    {
        var result = _validator.Validate(new RegisterUserCommand(new string('a', 65), "secret123"));
        result.IsValid.Should().BeFalse();
    }
}

public class LoginValidatorTests
{
    private readonly LoginValidator _validator = new();

    [Theory]
    [InlineData("alice", "secret123", true)]
    [InlineData("", "secret123", false)]
    [InlineData("alice", "", false)]
    public void LoginValidator_Cases(string name, string password, bool expectedValid)
    {
        var result = _validator.Validate(new LoginCommand(name, password));
        result.IsValid.Should().Be(expectedValid);
    }
}
