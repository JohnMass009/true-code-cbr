using FluentValidation;

namespace User.Application.Commands.RegisterUser;

public sealed class RegisterUserValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .Length(3, 64)
            .Matches("^[a-zA-Z0-9_]+$")
            .WithMessage("Name may contain only letters, digits and underscore.");

        // min 8 chars; no complexity rules — that is a UI password-strength
        // concern, not a server responsibility (specs/05).
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8);
    }
}
