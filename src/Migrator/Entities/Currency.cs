namespace Migrator.Entities;

public class Currency
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;   // ISO: USD, EUR, JPY
    public string Name { get; set; } = null!;    // "Доллар США" from CBR XML
    public int Nominal { get; set; }             // CBR quotes the rate per N units
    public decimal Rate { get; set; }            // raw rate from CBR per `Nominal` units
    public DateTime UpdatedAt { get; set; }
}
