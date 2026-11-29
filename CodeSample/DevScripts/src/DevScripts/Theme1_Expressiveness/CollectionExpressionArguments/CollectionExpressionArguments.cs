// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: Collection Expression Arguments               ║
// ║  Introduced: C# 15                                      ║
// ║  Theme: 1 — Expressiveness & Boilerplate Reduction      ║
// ╚══════════════════════════════════════════════════════════╝

namespace DevScripts.Theme1_Expressiveness.CollectionExpressionArguments;

/// <summary>
/// Demonstrates collection expression arguments — the C# 15
/// <c>with(...)</c> element that passes a capacity, a comparer, or
/// any other constructor argument to the collection a
/// <c>[...]</c> expression creates.
/// </summary>
public static class CollectionExpressionArgumentsDemo
{
    private static readonly string[] Tickers = ["MSFT", "AAPL", "NVDA", "AMZN"];

    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — How we did it before (C# 14)
    // ──────────────────────────────────────────────────────────

    public static void BeforeCollectionExpressionArguments()
    {
        Console.WriteLine("  BEFORE (C# 14 — Constructor arguments force the old syntax):");
        Console.WriteLine();

        // Need a capacity? Back to new + a loop (or AddRange).
        var watchlist = new List<string>(Tickers.Length * 2);
        foreach (var ticker in Tickers)
            watchlist.Add(ticker);

        // Need a comparer? Back to new + Add, one call per element.
        var symbols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        symbols.Add("AAPL");
        symbols.Add("aapl");
        symbols.Add("MSFT");

        Console.WriteLine($"    new List<string>(capacity) + Add    → Count={watchlist.Count}, Capacity={watchlist.Capacity}");
        Console.WriteLine($"    new HashSet<string>(comparer) + Add → Count={symbols.Count} [{string.Join(", ", symbols)}]");
        Console.WriteLine("    ⚠ The moment you need a constructor argument, [..] is off the table");
        Console.WriteLine("    ⚠ A plain [\"AAPL\", \"aapl\"] HashSet would silently use the default comparer");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — The modern way (C# 15)
    // ──────────────────────────────────────────────────────────

    public static void WithCollectionExpressionArguments()
    {
        Console.WriteLine("  AFTER (C# 15 — with(...) as the first element):");
        Console.WriteLine();

        // with(...) forwards its arguments to the collection's constructor
        List<string> watchlist = [with(capacity: Tickers.Length * 2), .. Tickers];

        // A comparer is just another constructor argument
        HashSet<string> symbols = [with(StringComparer.OrdinalIgnoreCase), "AAPL", "aapl", "MSFT"];

        Console.WriteLine($"    [with(capacity: n), .. tickers]     → Count={watchlist.Count}, Capacity={watchlist.Capacity}");
        Console.WriteLine($"    [with(OrdinalIgnoreCase), ...]      → Count={symbols.Count} [{string.Join(", ", symbols)}]");
        Console.WriteLine($"    symbols.Contains(\"msft\")            → {symbols.Contains("msft")}");

        Console.WriteLine();
        Console.WriteLine("    ✓ with(...) — constructor arguments without leaving [..]");
        Console.WriteLine("    ✓ Capacity, comparers, and spreads in a single expression");
        Console.WriteLine("    ✓ Must be the first element; arguments bind like a normal call");
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Collection expressions (C# 12) covered the common case, but
    // capacities and comparers pushed you straight back to new + Add.
    // The comparer case is the dangerous one: a HashSet or Dictionary
    // built with the default comparer compiles, runs, and quietly
    // treats "AAPL" and "aapl" as different keys. with(...) lets the
    // comparer live in the same expression as the elements.

    // GOING DEEPER:
    // with(...) is not a special capacity or comparer keyword. Its
    // argument list binds against the target type's constructors
    // (or the CollectionBuilder method's leading parameters), so
    // named arguments, overload resolution, and errors all work as
    // they would for a normal call. It is only valid as the first
    // element, and only once per expression.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Build an ImmutableHashSet<string> of exchange codes with
    // [with(StringComparer.OrdinalIgnoreCase), "NYSE", "nyse", "NASDAQ"]
    // (here with(...) feeds the CollectionBuilder method, not a
    // constructor) and confirm Count is 2. Then remove the with(...)
    // element and watch Count become 3.

    /// <summary>Runs the complete collection expression arguments demonstration.</summary>
    public static void Run()
    {
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine("  Feature: Collection Expression Arguments (C# 15)");
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine();

        BeforeCollectionExpressionArguments();
        WithCollectionExpressionArguments();

        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}
