using System.Text;
using CurrencyFetcher;
using CurrencyFetcher.Persistence;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Serilog;
using Serilog.Formatting.Compact;

// Register windows-1251 provider before any Encoding.GetEncoding("windows-1251")
// (CBR XML encoding) — typical .NET Core trap.
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateLogger();
builder.Services.AddSerilog();

builder.Services.Configure<FetcherOptions>(
    builder.Configuration.GetSection(FetcherOptions.SectionName));

var connStr = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<CurrencyDbContext>(opts =>
    opts.UseNpgsql(connStr).UseSnakeCaseNamingConvention());

builder.Services.AddHttpClient<CbrXmlClient>()
    .AddPolicyHandler(HttpPolicyExtensions
        .HandleTransientHttpError()
        // 3 retries with exponential backoff: 1s, 2s, 4s. No circuit breaker —
        // single source, no fallback, breaker would be cargo cult (specs/04).
        .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt))));

builder.Services.AddScoped<CurrencyUpserter>();
builder.Services.AddHostedService<CurrencyFetchWorker>();

var host = builder.Build();
host.Run();
