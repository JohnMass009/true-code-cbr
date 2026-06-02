namespace Finance.Domain;

// The single non-trivial business rule in the task: "rate per unit = CBR rate /
// nominal". Lives in Domain, pure, covered by Finance.DomainTests, and used on
// the production read path (GetRates handlers) — not a showcase method.
public sealed record Rate(decimal Value)
{
    public static Rate Normalize(decimal cbrRate, int nominal)
    {
        if (nominal <= 0)
            throw new ArgumentOutOfRangeException(nameof(nominal), "Nominal must be positive");
        if (cbrRate < 0)
            throw new ArgumentOutOfRangeException(nameof(cbrRate), "Rate must be non-negative");

        return new Rate(cbrRate / nominal);
    }
}
