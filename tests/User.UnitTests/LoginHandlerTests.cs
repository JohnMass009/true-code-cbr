using FluentAssertions;
using Moq;
using User.Application.Abstractions;
using User.Application.Commands.Login;
using User.Application.Errors;
using UserEntity = User.Domain.Entities.User;

namespace User.UnitTests;

public class LoginHandlerTests
{
    private readonly Mock<IUserRepository> _repo = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenIssuer> _tokenIssuer = new();

    private LoginHandler CreateSut() => new(_repo.Object, _hasher.Object, _tokenIssuer.Object);

    private static UserEntity ExistingUser() => new()
    {
        Id = Guid.NewGuid(),
        Name = "alice",
        PasswordHash = "stored-hash",
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task LoginHandler_ValidCredentials_ReturnsToken()
    {
        var user = ExistingUser();
        _repo.Setup(r => r.GetByNameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("secret123", "stored-hash")).Returns(true);
        _tokenIssuer.Setup(t => t.Issue(user.Id, "alice")).Returns("jwt-token");

        var result = await CreateSut().Handle(new LoginCommand("alice", "secret123"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("jwt-token");
    }

    [Fact]
    public async Task LoginHandler_UserNotFound_ReturnsInvalidCredentials()
    {
        _repo.Setup(r => r.GetByNameAsync("alice", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        var result = await CreateSut().Handle(new LoginCommand("alice", "secret123"), default);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<InvalidCredentialsError>();
        _tokenIssuer.Verify(t => t.Issue(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginHandler_WrongPassword_ReturnsInvalidCredentials()
    {
        var user = ExistingUser();
        _repo.Setup(r => r.GetByNameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("wrong", "stored-hash")).Returns(false);

        var result = await CreateSut().Handle(new LoginCommand("alice", "wrong"), default);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<InvalidCredentialsError>();
    }
}
