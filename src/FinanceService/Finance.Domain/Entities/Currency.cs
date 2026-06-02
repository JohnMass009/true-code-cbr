namespace Finance.Domain.Entities;

// Read-only by contract in Finance: written only by CurrencyFetcher. Stores the
// raw CBR rate per `Nominal` units; Finance normalizes on read via Rate.Normalize.
public class Currency
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Nominal { get; set; }
    public decimal Rate { get; set; }
    public DateTime UpdatedAt { get; set; }
}
