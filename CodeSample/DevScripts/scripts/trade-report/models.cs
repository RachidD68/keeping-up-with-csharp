// ╔══════════════════════════════════════════════════════════╗
// ║  Trade Report — Models                                  ║
// ║  Pulled into main.cs with: #:include models.cs          ║
// ╚══════════════════════════════════════════════════════════╝
//
// An included file is ordinary C#: types, usings, namespaces. It is
// not an entry point, so it holds no top-level statements.

/// <summary>A single executed trade.</summary>
record Trade(string Ticker, decimal Notional, DateOnly Day);

/// <summary>One row of the report: a ticker's total notional.</summary>
record TickerTotal(string Ticker, decimal Total, int TradeCount);

/// <summary>Stand-in for a real data source (database, REST API, CSV drop).</summary>
static class SampleTrades
{
    public static List<Trade> For(DateOnly day) =>
    [
        new("MSFT", 125_000m, day),
        new("AAPL", 98_500m, day),
        new("NVDA", 240_000m, day),
        new("MSFT", 60_250m, day),
        new("AAPL", 41_000m, day),
        new("AMZN", 77_800m, day),
    ];
}
