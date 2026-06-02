using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Errors;

namespace Finance.Application.Commands.SetFavorites;

public sealed class SetFavoritesHandler(
    ICurrencyRepository currencyRepository,
    IFavoritesRepository favoritesRepository)
    : IRequestHandler<SetFavoritesCommand, Result<IReadOnlyList<string>>>
{
    public async Task<Result<IReadOnlyList<string>>> Handle(
        SetFavoritesCommand command, CancellationToken cancellationToken)
    {
        var codes = command.Codes.Distinct(StringComparer.Ordinal).ToList();

        // Explicit existence check before writing — gives a clean 400 with the
        // list of unknown codes instead of a 500 from an FK violation (specs/06).
        var existing = await currencyRepository.GetExistingCodesAsync(codes, cancellationToken);
        var unknown = codes.Except(existing, StringComparer.Ordinal).ToList();
        if (unknown.Count != 0)
            return Result.Failure<IReadOnlyList<string>>(new UnknownCurrencyCodeError(unknown));

        await favoritesRepository.ReplaceAsync(command.UserId, codes, cancellationToken);
        return Result.Success<IReadOnlyList<string>>(codes);
    }
}
