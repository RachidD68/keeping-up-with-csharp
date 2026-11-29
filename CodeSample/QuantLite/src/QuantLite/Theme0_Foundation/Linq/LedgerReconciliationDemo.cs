// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: LINQ FullJoin and tuple-returning joins       ║
// ║  Introduced: .NET 11 (ships with C# 15)                 ║
// ║  Theme: 0 — The Foundation                              ║
// ╚══════════════════════════════════════════════════════════╝

namespace QuantLite.Theme0_Foundation.Linq;

/// <summary>A fill as recorded in our own trade ledger.</summary>
public sealed record LedgerFill(string OrderId, string Ticker, int Quantity, decimal Price);

/// <summary>A fill as reported back by the exchange drop copy.</summary>
public sealed record ExchangeFill(string OrderId, string Ticker, int Quantity, decimal Price);

/// <summary>How one OrderId reconciled.</summary>
public enum ReconStatus
{
    Matched,
    PriceMismatch,
    MissingInternally,
    MissingAtExchange
}

/// <summary>One line of the end-of-day reconciliation report.</summary>
public sealed record ReconLine(string OrderId, ReconStatus Status, string Detail);

/// <summary>
/// Demonstrates end-of-day reconciliation of internal ledger fills
/// against exchange fills using <c>Enumerable.FullJoin</c> and its
/// tuple-returning overload (no result selector).
/// </summary>
public static class LedgerReconciliationDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — How we did it before (.NET 10)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// .NET 10 added LeftJoin and RightJoin, but a full outer join
    /// still had to be assembled by hand: a left join for everything
    /// we know about, plus an anti-join for what only the exchange has.
    /// </summary>
    public static void BeforeFullJoin()
    {
        Console.WriteLine("  BEFORE (.NET 10 — LeftJoin + anti-join + Concat):");
        Console.WriteLine();

        var (ledger, exchange) = CreateSampleFills();

        var ourSide = ledger.LeftJoin(
            exchange,
            l => l.OrderId,
            x => x.OrderId,
            (l, x) => Classify(l, x));

        var ledgerIds = ledger.Select(l => l.OrderId).ToHashSet();
        var theirSideOnly = exchange
            .Where(x => !ledgerIds.Contains(x.OrderId))
            .Select(x => Classify(null, x));

        var report = ourSide.Concat(theirSideOnly).OrderBy(r => r.OrderId).ToList();

        Console.WriteLine($"    {report.Count} lines reconciled");
        Console.WriteLine("    ⚠ Two passes, a HashSet, and a Concat to express one idea");
        Console.WriteLine("    ⚠ Forget the anti-join and exchange-only fills vanish silently");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — The modern way (.NET 11)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// FullJoin keeps every key from both sides. The overload without
    /// a result selector yields (Outer, Inner) tuples where either side
    /// is null when that side has no match.
    /// </summary>
    public static void WithFullJoin()
    {
        Console.WriteLine("  AFTER (.NET 11 — FullJoin, tuple overload):");
        Console.WriteLine();

        var (ledger, exchange) = CreateSampleFills();

        var report = ledger
            .FullJoin(exchange, l => l.OrderId, x => x.OrderId)
            .Select(pair => Classify(pair.Outer, pair.Inner))
            .OrderBy(r => r.Status)
            .ThenBy(r => r.OrderId)
            .ToList();

        foreach (var line in report)
            Console.WriteLine($"    {line.OrderId,-9} {line.Status,-18} {line.Detail}");

        Console.WriteLine();
        Console.WriteLine("    Summary:");
        foreach (var group in report.CountBy(r => r.Status))
            Console.WriteLine($"      {group.Key,-18} {group.Value}");

        Console.WriteLine();
        Console.WriteLine("    ✓ One operator, both sides kept — nothing can drop out of the report");
        Console.WriteLine("    ✓ No result selector: each (Outer, Inner) pair feeds one tuple-pattern switch");
        Console.WriteLine("    ✓ Nullable annotations mark both elements as possibly null");
    }

    /// <summary>
    /// Classifies one joined pair. The tuple pattern covers all four
    /// shapes FullJoin can produce, so the switch is exhaustive.
    /// </summary>
    private static ReconLine Classify(LedgerFill? ours, ExchangeFill? theirs) => (ours, theirs) switch
    {
        ({ } l, null) =>
            new(l.OrderId, ReconStatus.MissingAtExchange, $"{l.Ticker} {l.Quantity} @ {l.Price:N2} not reported"),
        (null, { } x) =>
            new(x.OrderId, ReconStatus.MissingInternally, $"{x.Ticker} {x.Quantity} @ {x.Price:N2} not booked"),
        ({ } l, { } x) when l.Price != x.Price =>
            new(l.OrderId, ReconStatus.PriceMismatch, $"ledger {l.Price:N2} vs exchange {x.Price:N2}"),
        ({ } l, { }) =>
            new(l.OrderId, ReconStatus.Matched, $"{l.Ticker} {l.Quantity} @ {l.Price:N2}"),
        (null, null) =>
            throw new UnreachableException("A join never pairs two missing sides."),
    };

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Reconciliation is a full outer join by definition: the breaks
    // you care about are exactly the rows that exist on one side only.
    // Hand-built full joins were the classic place for a break to go
    // missing — the anti-join half gets dropped during a refactor and
    // the report goes quietly green. FullJoin makes the safe version
    // the short version.

    // GOING DEEPER:
    // - .NET 11 also adds tuple-returning overloads of Join, LeftJoin
    //   and RightJoin. Each takes an optional IEqualityComparer<TKey>,
    //   e.g. StringComparer.OrdinalIgnoreCase for venue-cased IDs.
    // - Tuple elements are named Outer and Inner. Deconstruct them
    //   directly: foreach (var (ours, theirs) in ledger.FullJoin(...)).
    // - For IQueryable sources, whether FullJoin translates to SQL
    //   FULL OUTER JOIN depends on the provider; check before relying
    //   on it against a database.
    // See also: Theme 0 — LINQ (TradeQueries.cs).

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add a QuantityMismatch status and a switch arm for it.
    // Where must the arm go relative to the PriceMismatch arm, and
    // what should happen when both price and quantity disagree?

    private static (List<LedgerFill> Ledger, List<ExchangeFill> Exchange) CreateSampleFills() =>
    (
        [
            new("ORD-1001", "AAPL", 100, 150.00m),
            new("ORD-1002", "MSFT", 50, 420.00m),
            new("ORD-1003", "NVDA", 20, 890.00m),
            new("ORD-1004", "TSLA", 30, 250.00m),
        ],
        [
            new("ORD-1001", "AAPL", 100, 150.00m),
            new("ORD-1002", "MSFT", 50, 420.05m),
            new("ORD-1004", "TSLA", 30, 250.00m),
            new("ORD-1005", "AMZN", 75, 185.00m),
        ]
    );

    /// <summary>Runs the complete ledger reconciliation demonstration.</summary>
    public static void Run()
    {
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine("  Feature: LINQ FullJoin (.NET 11)");
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine();

        BeforeFullJoin();
        WithFullJoin();

        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}
