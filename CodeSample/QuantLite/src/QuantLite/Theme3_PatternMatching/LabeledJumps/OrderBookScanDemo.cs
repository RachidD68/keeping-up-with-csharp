// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: Labeled break and continue                    ║
// ║  Introduced: C# 15                                      ║
// ║  Theme: 3 — Pattern Matching (control flow)             ║
// ╚══════════════════════════════════════════════════════════╝

namespace QuantLite.Theme3_PatternMatching.LabeledJumps;

/// <summary>A resting sell order on one price level of the book.</summary>
public sealed record RestingOrder(string Id, string Owner, int Quantity);

/// <summary>One ask level: a price and the orders queued at it, in time priority.</summary>
public sealed record PriceLevel(decimal Price, IReadOnlyList<RestingOrder> Orders);

/// <summary>The resting order chosen to fill an incoming buy.</summary>
public sealed record Fill(string OrderId, decimal Price, int Quantity);

/// <summary>
/// Demonstrates C# 15 labeled <c>break</c> and <c>continue</c> by
/// scanning an order book: price levels on the outside, resting
/// orders on the inside, and decisions made in the inner loop that
/// steer the outer one.
/// </summary>
public static class OrderBookScanDemo
{
    private const string OwnAccount = "QL-PROP";

    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — How we did it before (C# 14)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// A plain <c>break</c> or <c>continue</c> only reaches the
    /// innermost loop. To steer the outer loop from inside the
    /// inner one, we smuggled the decision out through bool flags.
    /// </summary>
    public static void BeforeLabeledJumps()
    {
        Console.WriteLine("  BEFORE (C# 14 — bool flags to escape a nested loop):");
        Console.WriteLine();

        var book = CreateAskBook();
        const int quantity = 300;
        const decimal limit = 101.00m;

        Fill? fill = null;
        foreach (var level in book)
        {
            if (level.Price > limit)
                break;

            var skipLevel = false;
            foreach (var order in level.Orders)
            {
                if (order.Owner == OwnAccount)
                {
                    skipLevel = true;           // self-trade: abandon this level...
                    break;                      // ...but this only leaves the inner loop
                }

                if (order.Quantity >= quantity)
                {
                    fill = new Fill(order.Id, level.Price, quantity);
                    break;                      // leaves the inner loop only
                }
            }

            if (skipLevel)
                continue;                       // re-test the flag one level up
            if (fill is not null)
                break;                          // and test the result again
        }

        PrintResult(fill);
        Console.WriteLine("    ⚠ Two flags and two re-checks to carry one decision outward");
        Console.WriteLine("    ⚠ Each inner 'break' means something different; the reader must trace both");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — The modern way (C# 15)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Label the outer loop and jump to it by name:
    /// <c>continue levels;</c> moves to the next price level, and
    /// <c>break levels;</c> stops the whole scan.
    /// </summary>
    public static void WithLabeledJumps()
    {
        Console.WriteLine("  AFTER (C# 15 — labeled break / continue):");
        Console.WriteLine();

        var book = CreateAskBook();
        const int quantity = 300;
        const decimal limit = 101.00m;

        Fill? fill = null;
        levels:
        foreach (var level in book)
        {
            if (level.Price > limit)
                break;                          // plain break: already in the outer loop

            foreach (var order in level.Orders)
            {
                if (order.Owner == OwnAccount)
                    continue levels;            // self-trade prevention: skip the whole level

                if (order.Quantity >= quantity)
                {
                    fill = new Fill(order.Id, level.Price, quantity);
                    break levels;               // first fill wins: stop scanning the book
                }
            }
        }

        PrintResult(fill);
        Console.WriteLine("    ✓ No flags: the jump names the loop it acts on");
        Console.WriteLine("    ✓ 'continue levels' and 'break levels' read as the trading rule they implement");
        Console.WriteLine("    ✓ Unlabeled break/continue still mean what they always meant");
    }

    private static void PrintResult(Fill? fill)
    {
        Console.WriteLine("    Buy 300 @ limit 101.00 against the ask book:");
        Console.WriteLine(fill is null
            ? "      No fill within the limit"
            : $"      Filled {fill.Quantity} against {fill.OrderId} at {fill.Price:N2}");
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Matching engines, risk scans, and reconciliation jobs are all
    // nested loops where the interesting decision happens deep inside
    // and has to act on an outer loop. The flag-and-recheck idiom
    // works, but it spreads one decision across three places. A
    // labeled jump keeps the decision and its effect on one line.

    // GOING DEEPER:
    // - The label goes on the statement itself (for, foreach, while,
    //   do). A labeled break must name an enclosing loop or switch
    //   statement (CS9393 otherwise); a labeled continue must name an
    //   enclosing loop.
    // - This is not goto: a labeled break can only exit something that
    //   encloses it, and a labeled continue can only start the next
    //   iteration of an enclosing loop. Control still flows in the
    //   shape of the loops you wrote.
    // - Before C# 15, the other escape hatch was extracting the inner
    //   loop into a method and using 'return'. That is still the right
    //   call when the inner loop deserves a name of its own.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add a third loop over trading venues around the levels
    // loop. Label it 'venues' and make a venue-wide halt flag on a
    // RestingOrder skip straight to the next venue with
    // 'continue venues;'.

    private static List<PriceLevel> CreateAskBook() =>
    [
        new(100.50m, [new("A-101", "FUND-7", 200), new("A-102", OwnAccount, 500)]),
        new(100.75m, [new("A-201", "MM-3", 100), new("A-202", "FUND-2", 400), new("A-203", "MM-3", 900)]),
        new(101.00m, [new("A-301", "MM-1", 1_000)]),
        new(101.25m, [new("A-401", "MM-1", 5_000)]),
    ];

    /// <summary>Runs the complete labeled break/continue demonstration.</summary>
    public static void Run()
    {
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine("  Feature: Labeled break / continue (C# 15)");
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine();

        BeforeLabeledJumps();
        WithLabeledJumps();

        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}
