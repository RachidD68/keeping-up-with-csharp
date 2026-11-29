// Chapter 3 — Data Modeling & Functional Techniques — NEW IN C# 15
// ----------------------------------------------------------------
// Exercise: QuantLite's price feed answers a quote request in one
//   of three ways: a live quote with a bid and an ask, a stale
//   quote with its last price and age, or an unknown ticker.
//   Declare a record for each (LiveQuote, StaleQuote,
//   UnknownTicker) and a union QuoteResult over the three. Write
//   GetQuote(string ticker) so that it returns each case directly,
//   and a Describe switch expression that covers every case
//   without a discard arm. Run it over an array of four
//   QuoteResult values whose last slot is never assigned, and make
//   sure that slot prints a message instead of throwing.
//
// Hint: An unassigned array element is default(QuoteResult). Look
//   at which arm TradeResult's Describe method carries for exactly
//   that situation.
// ----------------------------------------------------------------

namespace KeepUpCs.Exercises.Ch03;

public sealed record LiveQuote(string Ticker, decimal Bid, decimal Ask);
public sealed record StaleQuote(string Ticker, decimal LastPrice, TimeSpan Age);
public sealed record UnknownTicker(string Ticker);

// ── C# 15 — one type, exactly three cases ───────────────────────
public union QuoteResult(LiveQuote, StaleQuote, UnknownTicker);

public static class CSharp15Demo
{
    private static QuoteResult GetQuote(string ticker) => ticker switch
    {
        // Each case converts to QuoteResult through its generated constructor.
        "AAPL" => new LiveQuote(ticker, 150.10m, 150.12m),
        "MSFT" => new StaleQuote(ticker, 412.35m, TimeSpan.FromSeconds(42)),
        _ => new UnknownTicker(ticker),
    };

    // Exhaustive over the three cases; the null arm handles default(QuoteResult).
    private static string Describe(QuoteResult result) => result switch
    {
        LiveQuote q => $"{q.Ticker}: bid {q.Bid:N2} / ask {q.Ask:N2}",
        StaleQuote s => $"{s.Ticker}: last {s.LastPrice:N2}, {s.Age.TotalSeconds:N0}s old",
        UnknownTicker u => $"{u.Ticker}: no such ticker",
        null => "(empty slot: the QuoteResult was never assigned)",
    };

    public static void Run()
    {
        Console.WriteLine("Ch03 New in C# 15 — QuoteResult union");
        Console.WriteLine(new string('─', 60));

        var results = new QuoteResult[4];
        results[0] = GetQuote("AAPL");
        results[1] = GetQuote("MSFT");
        results[2] = GetQuote("ZZZZ");
        // results[3] is left as default(QuoteResult) on purpose.

        foreach (var result in results)
            Console.WriteLine($"  {Describe(result)}");
    }
}
