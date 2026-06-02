using Finance.Application.Common;

namespace Finance.Application.Errors;

public sealed record UnknownCurrencyCodeError(IReadOnlyCollection<string> Codes)
    : Error("finance.unknown_currency_codes", $"Codes not found: {string.Join(", ", Codes)}");
