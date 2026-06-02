namespace CurrencyFetcher.Persistence;

// Fetcher's own narrow entity copy (no Shared project). Fetcher only UPSERTs.
public class Currency
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Nominal { get; set; }
    public decimal Rate { get; set; }
    public DateTime UpdatedAt { get; set; }
}
