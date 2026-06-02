using System.Globalization;
using System.Text;
using System.Xml.Linq;
using CurrencyFetcher.Models;
using Microsoft.Extensions.Options;

namespace CurrencyFetcher;

public sealed class CbrXmlClient(
    HttpClient http,
    IOptions<FetcherOptions> options,
    ILogger<CbrXmlClient> logger)
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    public async Task<IReadOnlyList<CbrCurrency>> FetchAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync(options.Value.CbrEndpoint, ct);
        response.EnsureSuccessStatusCode();

        // CBR XML is windows-1251; the provider is registered in Program.cs.
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream, Encoding.GetEncoding("windows-1251"));
        var doc = XDocument.Load(reader);

        var result = new List<CbrCurrency>();
        foreach (var valute in doc.Descendants("Valute"))
        {
            var code = valute.Element("CharCode")?.Value?.Trim();
            var name = valute.Element("Name")?.Value?.Trim();
            var nominalStr = valute.Element("Nominal")?.Value?.Trim();
            var valueStr = valute.Element("Value")?.Value?.Trim();

            // Invalid single record -> Warning + skip this currency, keep the rest.
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(name)
                || !int.TryParse(nominalStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var nominal)
                || nominal <= 0
                || !decimal.TryParse(valueStr, NumberStyles.Number, RuCulture, out var rate))
            {
                logger.LogWarning(
                    "Skipping invalid currency record: code={Code} nominal={Nominal} value={Value}",
                    code, nominalStr, valueStr);
                continue;
            }

            result.Add(new CbrCurrency(code, name, nominal, rate));
        }

        return result;
    }
}
