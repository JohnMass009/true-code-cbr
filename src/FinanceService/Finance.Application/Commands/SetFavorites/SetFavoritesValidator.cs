using FluentValidation;

namespace Finance.Application.Commands.SetFavorites;

public sealed class SetFavoritesValidator : AbstractValidator<SetFavoritesCommand>
{
    public SetFavoritesValidator()
    {
        RuleFor(x => x.Codes).NotNull();
        RuleForEach(x => x.Codes)
            .NotEmpty()
            .Length(3)
            .WithMessage("Each currency code must be exactly 3 characters.");
    }
}
