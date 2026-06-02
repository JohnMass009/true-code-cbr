using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using User.Application.Abstractions;
using User.Application.Commands.RegisterUser;
using User.Application.Errors;
using UserEntity = User.Domain.Entities.User;

namespace User.UnitTests;

public class RegisterUserHandlerTests
{
    private readonly Mock<IUserRepository> _repo = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly FakeTimeProvider _clock = new(DateTimeOffset.Parse("2026-06-01T00:00:00Z"));

    private RegisterUserHandler CreateSut() => new(_repo.Object, _hasher.Object, _clock);

    [Fact]
    public async Task RegisterUserHandler_ValidInput_CreatesUser()
    {
        _hasher.Setup(h => h.Hash("secret123")).Returns("hashed");
        _repo.Setup(r => r.AddAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await CreateSut().Handle(new RegisterUserCommand("alice", "secret123"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be("alice");
        result.Value.Id.Should().NotBeEmpty();
        _hasher.Verify(h => h.Hash("secret123"), Times.Once);
        _repo.Verify(r => r.AddAsync(
            It.Is<UserEntity>(u => u.Name == "alice" && u.PasswordHash == "hashed"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterUserHandler_UsernameTaken_ReturnsConflictError()
    {
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _repo.Setup(r => r.AddAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await CreateSut().Handle(new RegisterUserCommand("alice", "secret123"), default);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<UsernameAlreadyTakenError>();
    }
}
