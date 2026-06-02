namespace CurrencyFetcher;

public sealed class FetcherOptions
{
    public const string SectionName = "Fetcher";

    // 6 hours: CBR publishes once a day (~12:00 MSK). 1h would be needless load;
    // 24h would mean a day without data after a failed cycle (specs/04).
    public int IntervalSeconds { get; set; } = 21600;

    public string CbrEndpoint { get; set; } = "http://www.cbr.ru/scripts/XML_daily.asp";
}
