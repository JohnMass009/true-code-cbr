namespace CurrencyFetcher.Models;

// Raw values as CBR gives them: Rate is per `Nominal` units, not normalized.
// Normalization is Finance's job (Rate.Normalize) — see specs/04.
public sealed record CbrCurrency(string Code, string Name, int Nominal, decimal Rate);
