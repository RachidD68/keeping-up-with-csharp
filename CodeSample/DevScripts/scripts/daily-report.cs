// ╔══════════════════════════════════════════════════════════╗
// ║  File-Based App: Daily Trade Report                     ║
// ║  Run directly: dotnet run daily-report.cs               ║
// ║  Requires: .NET 10 SDK or later                         ║
// ╚══════════════════════════════════════════════════════════╝
//
// The book's daily-report script, made cross-platform: the report
// goes to Path.GetTempPath() instead of a hard-coded /tmp, so the
// same file runs unchanged on Windows, macOS, and Linux.
//
// File-based apps default to PublishAot=true, and under AOT the
// reflection-based JsonSerializer is switched off: without the
// #:property line below, Serialize throws "Reflection-based
// serialization has been disabled for this application". Opting out
// of AOT keeps the anonymous-type projection. To stay AOT-friendly
// instead, project into a named record and serialize it through a
// [JsonSerializable] JsonSerializerContext.
//
// To run: dotnet run daily-report.cs
// (from the scripts/ directory or with the full path)

#:property PublishAot=false

using System.Text.Json;

var today = DateOnly.FromDateTime(DateTime.UtcNow);
var output = Path.Combine(Path.GetTempPath(), $"report-{today:yyyy-MM-dd}.json");

var trades = await FetchTradesAsync(today);

var summary = trades
    .GroupBy(t => t.Ticker)
    .Select(g => new { Ticker = g.Key, Total = g.Sum(t => t.Notional) })
    .OrderByDescending(x => x.Total)
    .Take(10)
    .ToArray();

var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
await File.WriteAllTextAsync(output, json);

Console.WriteLine($"Wrote {summary.Length} tickers to {output}");
Console.WriteLine(json);

async Task<List<Trade>> FetchTradesAsync(DateOnly day)
{
    // Stand-in for a real data source (database, REST API, CSV drop).
    return
    [
        new("MSFT", 125_000m),
        new("AAPL", 98_500m),
        new("NVDA", 240_000m),
        new("MSFT", 60_250m),
        new("AAPL", 41_000m),
        new("AMZN", 77_800m),
    ];
}

record Trade(string Ticker, decimal Notional);
