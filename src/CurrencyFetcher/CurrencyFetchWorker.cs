using Microsoft.Extensions.Options;
using Serilog.Context;

namespace CurrencyFetcher;

public sealed class CurrencyFetchWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<FetcherOptions> options,
    ILogger<CurrencyFetchWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var interval = TimeSpan.FromSeconds(options.Value.IntervalSeconds);

        while (!ct.IsCancellationRequested)
        {
            // Correlation id per cycle (no HttpContext here) for log tracing.
            using (LogContext.PushProperty("CorrelationId", Guid.NewGuid().ToString()))
            {
                try
                {
                    // Scope per cycle: the worker is a singleton, DbContext/upserter
                    // are scoped — resolving them per cycle avoids captive deps.
                    using var scope = scopeFactory.CreateScope();
                    var client = scope.ServiceProvider.GetRequiredService<CbrXmlClient>();
                    var upserter = scope.ServiceProvider.GetRequiredService<CurrencyUpserter>();

                    var currencies = await client.FetchAsync(ct);
                    await upserter.UpsertAsync(currencies, ct);
                    logger.LogInformation("Currency fetch succeeded: {Count} updated", currencies.Count);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw; // graceful shutdown
                }
                catch (Exception ex)
                {
                    // Top-level catch is acceptable only here: the alternative is
                    // crashing the process and losing all future cycles (specs/13).
                    // We do NOT write to DB on failure — old rates stay valid.
                    logger.LogError(ex, "Currency fetch cycle failed");
                }
            }

            try
            {
                await Task.Delay(interval, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
