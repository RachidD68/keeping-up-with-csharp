// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: Union Types                                   ║
// ║  Introduced: C# 15                                      ║
// ║  Theme: 2 — Data Modeling                               ║
// ╚══════════════════════════════════════════════════════════╝

namespace QuantLite.Theme2_DataModeling.UnionTypes;

// ──────────────────────────────────────────────────────────
// The three things that can happen when an order is submitted.
// None of them shares a base class with the others, and they
// don't need to: the union below is what ties them together.
// ──────────────────────────────────────────────────────────

/// <summary>The order was filled.</summary>
public sealed record TradeExecuted(Guid OrderId, decimal FillPrice);

/// <summary>The account lacked the margin to carry the position.</summary>
public sealed record MarginRejected(decimal Shortfall);

/// <summary>The venue was closed; the order can be resubmitted at <paramref name="NextOpen"/>.</summary>
public sealed record MarketClosed(DateTimeOffset NextOpen);

/// <summary>
/// The result of submitting an order: exactly one of three cases.
/// Each case converts implicitly to TradeResult (a union conversion
/// that calls a generated constructor), and the compiler treats a
/// switch over the three cases as exhaustive.
/// </summary>
public union TradeResult(TradeExecuted, MarginRejected, MarketClosed);

/// <summary>
/// Demonstrates C# 15 union types for modeling an order-submission
/// result whose cases are unrelated types, with compiler-checked
/// exhaustive switches.
/// </summary>
public static class TradeResultUnionDemo
{
    /// <summary>A minimal order ticket for the demo.</summary>
    private sealed record OrderTicket(Guid Id, string Ticker, int Quantity, decimal LimitPrice);

    private const decimal InitialMarginRate = 0.25m;

    private static readonly DateTimeOffset _nextOpen =
        new(2026, 11, 19, 14, 30, 0, TimeSpan.Zero);

    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — How we did it before (C# 14)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Before unions, "one of these three types" was spelled
    /// <c>object</c> (or an empty marker interface). Every consumer
    /// needed a fallback arm, and forgetting a case compiled cleanly.
    /// </summary>
    public static void BeforeUnions()
    {
        Console.WriteLine("  BEFORE (C# 14 — object return + type tests):");
        Console.WriteLine();

        var order = new OrderTicket(Guid.Parse("7f3c9a10-0000-4000-8000-000000000001"), "AAPL", 100, 150.00m);

        object[] results =
        [
            SubmitLegacy(order, availableMargin: 10_000m, marketOpen: true),
            SubmitLegacy(order, availableMargin: 1_000m, marketOpen: true),
            SubmitLegacy(order, availableMargin: 10_000m, marketOpen: false),
        ];

        foreach (var result in results)
            Console.WriteLine($"    {DescribeLegacy(result)}");

        Console.WriteLine("    ⚠ The signature says 'object' — callers must read the code to learn the cases");
        Console.WriteLine("    ⚠ MarketClosed fell into the fallback arm; the compiler never noticed");
        Console.WriteLine();
    }

    private static object SubmitLegacy(OrderTicket order, decimal availableMargin, bool marketOpen)
    {
        if (!marketOpen)
            return new MarketClosed(_nextOpen);

        var required = order.Quantity * order.LimitPrice * InitialMarginRate;
        if (required > availableMargin)
            return new MarginRejected(required - availableMargin);

        return new TradeExecuted(order.Id, order.LimitPrice);
    }

    private static string DescribeLegacy(object result) => result switch
    {
        TradeExecuted t => $"Filled {ShortId(t.OrderId)} at {t.FillPrice:N2}",
        MarginRejected m => $"Rejected: short {m.Shortfall:N2} of margin",
        // MarketClosed was forgotten — and nothing forces us to handle it.
        _ => $"Unknown result: {result.GetType().Name}"
    };

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — The modern way (C# 15)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// A union names the closed set of cases in the type itself.
    /// Returning a case converts implicitly, and a switch that
    /// covers every case needs no discard arm.
    /// </summary>
    public static void WithUnions()
    {
        Console.WriteLine("  AFTER (C# 15 — union TradeResult):");
        Console.WriteLine();

        var order = new OrderTicket(Guid.Parse("7f3c9a10-0000-4000-8000-000000000001"), "AAPL", 100, 150.00m);

        TradeResult[] results =
        [
            Submit(order, availableMargin: 10_000m, marketOpen: true),
            Submit(order, availableMargin: 1_000m, marketOpen: true),
            Submit(order, availableMargin: 10_000m, marketOpen: false),
        ];

        foreach (var result in results)
            Console.WriteLine($"    {Describe(result)}");

        Console.WriteLine();

        // A default union holds no case at all: its contents are null.
        // That is why Describe carries a null arm — without one, this
        // call would compile and then throw SwitchExpressionException.
        Console.WriteLine("    default(TradeResult):");
        TradeResult unset = default;
        Console.WriteLine($"    {Describe(unset)}");

        Console.WriteLine();
        Console.WriteLine("    ✓ The signature lists every case: TradeExecuted, MarginRejected, MarketClosed");
        Console.WriteLine("    ✓ 'return new MarketClosed(...)' converts implicitly — no wrapper calls");
        Console.WriteLine("    ✓ Drop an arm from Describe and CS8509 flags it (a build error under TreatWarningsAsErrors)");
        Console.WriteLine("    ✓ The null arm covers default(TradeResult) instead of throwing at run time");
    }

    private static TradeResult Submit(OrderTicket order, decimal availableMargin, bool marketOpen)
    {
        if (!marketOpen)
            return new MarketClosed(_nextOpen);

        var required = order.Quantity * order.LimitPrice * InitialMarginRate;
        if (required > availableMargin)
            return new MarginRejected(required - availableMargin);

        return new TradeExecuted(order.Id, order.LimitPrice);
    }

    /// <summary>
    /// Exhaustive over the three cases, plus a null arm for a
    /// default-initialized union. No discard arm is needed.
    /// </summary>
    public static string Describe(TradeResult result) => result switch
    {
        TradeExecuted t => $"Filled {ShortId(t.OrderId)} at {t.FillPrice:N2}",
        MarginRejected m => $"Rejected: short {m.Shortfall:N2} of margin",
        MarketClosed c => $"Market closed — resubmit after {c.NextOpen:yyyy-MM-dd HH:mm} UTC",
        null => "No result: the TradeResult was never assigned",
    };

    private static string ShortId(Guid id) => id.ToString()[..8];

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Order submission has a small, fixed set of outcomes, and each
    // outcome carries different data. Before C# 15 we either forced
    // them under a shared base class they had no business sharing,
    // or returned object and hoped every caller remembered every
    // case. A union states the set once, in the type, and the
    // compiler holds every switch to it.

    // GOING DEEPER:
    // - The compiler emits the union as a struct with one public
    //   constructor per case and an object? Value property.
    //   default(TradeResult) therefore holds null, which is why the
    //   null arm belongs in every switch over a union you didn't
    //   construct yourself (arrays, fields, deserialized data).
    // - Value-type cases are boxed into that Value. The cases here
    //   are records (reference types), so nothing is boxed.
    // - The cases don't have to be related. Compare the closed record
    //   hierarchy in Theme 10 (Capstone Pattern 8,
    //   Theme10_Capstone/ExhaustiveDomainModelingPattern.cs), where the
    //   cases DO share a base type and the base type itself is what
    //   closes the set.
    // See also: Theme 3 — Switch Expressions; Theme 10 — Capstone,
    // Pattern 8: Exhaustive Domain Modeling.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add a fourth case, PartiallyFilled(Guid OrderId, int
    // FilledQuantity, decimal AveragePrice), to the union. Build and
    // note which switch the compiler flags; then handle it.
    // TODO: Delete the null arm from Describe and run the demo again
    // to see what default(TradeResult) does without it.

    /// <summary>Runs the complete union types demonstration.</summary>
    public static void Run()
    {
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine("  Feature: Union Types (C# 15)");
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine();

        BeforeUnions();
        WithUnions();

        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}
