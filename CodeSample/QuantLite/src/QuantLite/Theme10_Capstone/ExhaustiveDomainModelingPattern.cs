// ╔══════════════════════════════════════════════════════════╗
// ║  Theme 10 — Capstone Pattern 8: Exhaustive Domain       ║
// ║  Modeling                                               ║
// ║  "Close the set of shapes your data can take, and let   ║
// ║   the compiler find every place that must change"       ║
// ╚══════════════════════════════════════════════════════════╝
//
// Features Combined:
// ┌─────────────────────────────┬──────────┬─────────────────┐
// │ Feature                     │ C# Ver.  │ Theme           │
// ├─────────────────────────────┼──────────┼─────────────────┤
// │ Closed Hierarchies          │ C# 15    │ Theme 4         │
// │ Union Types                 │ C# 15    │ Theme 2         │
// │ Records                     │ C# 9     │ Theme 2         │
// │ Init-Only Properties        │ C# 9     │ Theme 2         │
// │ Required Members            │ C# 11    │ Theme 2         │
// │ Switch Expressions          │ C# 8     │ Theme 3         │
// │ Property Patterns           │ C# 8     │ Theme 3         │
// │ Collection Expressions      │ C# 12    │ Theme 1         │
// └─────────────────────────────┴──────────┴─────────────────┘
//
// Scenario: a settlement desk prices margin for three instrument
// kinds and settles a batch of trade tickets. The instrument set is
// a closed record hierarchy (the cases share data and a base type);
// the settlement outcome is a union (the cases share nothing). Every
// switch over either is exhaustive with no discard arm, so adding an
// instrument or an outcome breaks the build at each place that must
// handle it, instead of failing at run time on the desk.

namespace QuantLite.Theme10_Capstone;

// ──────────────────────────────────────────────────────────
// Domain: a closed instrument hierarchy
// ──────────────────────────────────────────────────────────

/// <summary>Call or put.</summary>
public enum OptionRight
{
    Call,
    Put
}

/// <summary>
/// Every tradable instrument. <c>closed</c> makes the record implicitly
/// abstract and limits direct derivation to this assembly, so the
/// compiler knows Equity, Option and Future are the only cases.
/// </summary>
public closed record Instrument
{
    public required string Symbol { get; init; }

    /// <summary>Units per contract: 1 for shares, 100 for listed equity options.</summary>
    public int Multiplier { get; init; } = 1;
}

/// <summary>A listed share.</summary>
public sealed record Equity : Instrument
{
    public required decimal LastPrice { get; init; }
}

/// <summary>A long listed option; the premium is paid in full.</summary>
public sealed record Option : Instrument
{
    public required OptionRight Right { get; init; }
    public required decimal Strike { get; init; }
    public required decimal Premium { get; init; }
}

/// <summary>An exchange-traded future, margined per contract.</summary>
public sealed record Future : Instrument
{
    public required DateOnly Expiry { get; init; }
    public required decimal InitialMarginPerContract { get; init; }
}

/// <summary>A trade waiting to be settled.</summary>
public sealed record TradeTicket
{
    public required string Id { get; init; }
    public required Instrument Instrument { get; init; }
    public required int Quantity { get; init; }
    public required DateOnly TradeDate { get; init; }
}

// ──────────────────────────────────────────────────────────
// Domain: the settlement outcome, as a union
// ──────────────────────────────────────────────────────────

/// <summary>The ticket settled and margin was posted.</summary>
public sealed record Settled(string TicketId, string Symbol, decimal MarginPosted);

/// <summary>The ticket needs more collateral before it can settle.</summary>
public sealed record MarginCall(string TicketId, decimal Shortfall);

/// <summary>The ticket can never settle as written.</summary>
public sealed record Rejected(string TicketId, string Reason);

/// <summary>Exactly one of the three settlement results.</summary>
public union TradeOutcome(Settled, MarginCall, Rejected);

/// <summary>
/// Capstone Pattern 8: exhaustive domain modeling with a closed record
/// hierarchy, a union result type, required/init records and
/// discard-free switch expressions.
/// </summary>
public static class ExhaustiveDomainModelingPatternDemo
{
    private const decimal EquityMarginRate = 0.25m;

    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — How we did it before (C# 14)
    // ──────────────────────────────────────────────────────────

    // An abstract record is open to any subclass, anywhere. The switch
    // below needs a discard arm to be exhaustive, so when someone adds a
    // bond, the build stays green and the desk finds out at run time.
    private abstract record LegacyInstrument(string Symbol);
    private sealed record LegacyEquity(string Symbol, decimal LastPrice) : LegacyInstrument(Symbol);
    private sealed record LegacyFuture(string Symbol, decimal InitialMargin) : LegacyInstrument(Symbol);
    private sealed record LegacyBond(string Symbol, decimal Haircut) : LegacyInstrument(Symbol); // added later

    private static decimal LegacyMarginFor(LegacyInstrument instrument) => instrument switch
    {
        LegacyEquity e => e.LastPrice * EquityMarginRate,
        LegacyFuture f => f.InitialMargin,
        _ => throw new NotSupportedException($"No margin rule for {instrument.GetType().Name}")
    };

    /// <summary>Shows the open hierarchy failing at run time.</summary>
    public static void BeforeExhaustiveModeling()
    {
        Console.WriteLine("  BEFORE (C# 14 — abstract record + discard arm):");
        Console.WriteLine();

        LegacyInstrument[] book =
        [
            new LegacyEquity("AAPL", 150.00m),
            new LegacyFuture("ESZ6", 12_500m),
            new LegacyBond("UST-10Y", 0.02m),
        ];

        foreach (var instrument in book)
        {
            try
            {
                Console.WriteLine($"    {instrument.Symbol,-8} margin {LegacyMarginFor(instrument),12:N2}");
            }
            catch (NotSupportedException ex)
            {
                Console.WriteLine($"    {instrument.Symbol,-8} 💥 {ex.Message}");
            }
        }

        Console.WriteLine("    ⚠ LegacyBond compiled cleanly — the discard arm hid the missing rule");
        Console.WriteLine("    ⚠ The result type (decimal or exception) says nothing about failure modes");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — The modern way (C# 15)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Margin per share or contract. Exhaustive over the closed hierarchy:
    /// no discard arm, and adding a fourth instrument is CS8509 here.
    /// </summary>
    public static decimal MarginFor(Instrument instrument) => instrument switch
    {
        Equity e => e.LastPrice * e.Multiplier * EquityMarginRate,
        Option o => o.Premium * o.Multiplier,
        Future f => f.InitialMarginPerContract,
    };

    /// <summary>A one-line label, using nested property patterns.</summary>
    public static string Label(Instrument instrument) => instrument switch
    {
        Equity e => $"{e.Symbol} shares",
        Option { Right: OptionRight.Call } o => $"{o.Symbol} {o.Strike:N0} call",
        Option o => $"{o.Symbol} {o.Strike:N0} put",
        Future f => $"{f.Symbol} future (exp {f.Expiry:yyyy-MM-dd})",
    };

    /// <summary>
    /// Settles one ticket. Each return converts implicitly to the
    /// union, so the signature lists every way settlement can end.
    /// </summary>
    public static TradeOutcome Settle(TradeTicket ticket, decimal availableCollateral)
    {
        if (ticket.Quantity <= 0)
            return new Rejected(ticket.Id, "quantity must be positive");

        if (ticket.Instrument is Future { Expiry: var expiry } && expiry <= ticket.TradeDate)
            return new Rejected(ticket.Id, $"{ticket.Instrument.Symbol} expired {expiry:yyyy-MM-dd}");

        var required = MarginFor(ticket.Instrument) * ticket.Quantity;

        return required <= availableCollateral
            ? new Settled(ticket.Id, ticket.Instrument.Symbol, required)
            : new MarginCall(ticket.Id, required - availableCollateral);
    }

    /// <summary>Exhaustive over the union, with a null arm for default(TradeOutcome).</summary>
    public static string Report(TradeOutcome outcome) => outcome switch
    {
        Settled s => $"✅ {s.TicketId} settled {s.Symbol}, posted {s.MarginPosted:N2}",
        MarginCall m => $"📞 {m.TicketId} margin call, short {m.Shortfall:N2}",
        Rejected r => $"❌ {r.TicketId} rejected: {r.Reason}",
        null => "❓ no outcome recorded",
    };

    /// <summary>Runs the settle pipeline over a batch of tickets.</summary>
    public static void WithExhaustiveModeling()
    {
        Console.WriteLine("  AFTER (C# 15 — closed record hierarchy + union outcome):");
        Console.WriteLine();

        var tradeDate = new DateOnly(2026, 11, 18);
        var tickets = CreateTickets(tradeDate);

        Console.WriteLine("    Margin per share / contract:");
        foreach (var ticket in tickets)
            Console.WriteLine($"      {Label(ticket.Instrument),-32} {MarginFor(ticket.Instrument),12:N2}");

        Console.WriteLine();
        Console.WriteLine("    Settling the batch against 60,000.00 collateral:");

        var collateral = 60_000m;
        List<TradeOutcome> outcomes = [];
        foreach (var ticket in tickets)
        {
            var outcome = Settle(ticket, collateral);
            if (outcome is Settled settled)
                collateral -= settled.MarginPosted;

            outcomes.Add(outcome);
            Console.WriteLine($"      {Report(outcome)}");
        }

        var posted = outcomes.Sum(o => o switch
        {
            Settled s => s.MarginPosted,
            MarginCall or Rejected => 0m,
            null => 0m,
        });

        Console.WriteLine();
        Console.WriteLine($"    Margin posted: {posted:N2}   Collateral left: {collateral:N2}");
        Console.WriteLine();
        Console.WriteLine("    ✓ Instrument is closed: MarginFor and Label need no discard arm");
        Console.WriteLine("    ✓ Add 'sealed record Bond : Instrument' and both switches report CS8509");
        Console.WriteLine("    ✓ Settle's return type names every outcome; Report must handle all three");
        Console.WriteLine("    ✓ required/init records: no ticket or instrument can be half-built");
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // A discard arm is a promise that "everything else" is handled.
    // In a domain that grows — new instruments, new settlement
    // results — that promise goes stale without anyone noticing.
    // Closing the set turns each future addition into a list of
    // compile errors, one per decision the new case needs.

    // GOING DEEPER — closed hierarchy or union?
    // - Use a closed hierarchy when the cases are kinds of one thing
    //   and share data (every Instrument has a Symbol and Multiplier).
    // - Use a union when the cases are unrelated types that happen to
    //   be the possible answers to one question (Settled, MarginCall,
    //   Rejected share nothing but the question "how did it end?").
    // - closed is not transitive: Equity, Option and Future are sealed
    //   here, but a derived record left unsealed is open again.
    // - Instrument is a non-nullable reference, so its switches need no
    //   null arm. A union is a struct whose default holds null, so its
    //   switches keep one.

    // PRODUCTION NOTES:
    // 1. Keep the margin rules beside the hierarchy, as switch
    //    expressions, rather than as virtual methods on each record.
    //    The compiler then checks the rules table as a whole.
    // 2. A closed base can only be derived from directly inside its
    //    own assembly (CS9382 anywhere else), so a shared contracts
    //    assembly owns the full set.
    // 3. Persisting a union: store a discriminator column alongside
    //    the case payload; map it back with the same exhaustive switch.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add 'public sealed record Bond : Instrument' with a
    // required Haircut. Build, then fix each CS8509 the compiler
    // reports. Count them: that list is your change checklist.
    // TODO: Add a Deferred(string TicketId, DateOnly RetryOn) case to
    // TradeOutcome for tickets on a market holiday.

    private static List<TradeTicket> CreateTickets(DateOnly tradeDate) =>
    [
        new()
        {
            Id = "T-001",
            Instrument = new Equity { Symbol = "AAPL", LastPrice = 150.00m },
            Quantity = 200,
            TradeDate = tradeDate,
        },
        new()
        {
            Id = "T-002",
            Instrument = new Option { Symbol = "MSFT", Right = OptionRight.Call, Strike = 450m, Premium = 6.40m, Multiplier = 100 },
            Quantity = 10,
            TradeDate = tradeDate,
        },
        new()
        {
            Id = "T-003",
            Instrument = new Future { Symbol = "ESZ6", Expiry = new DateOnly(2026, 12, 18), InitialMarginPerContract = 12_500m },
            Quantity = 4,
            TradeDate = tradeDate,
        },
        new()
        {
            Id = "T-004",
            Instrument = new Future { Symbol = "ESU6", Expiry = new DateOnly(2026, 9, 18), InitialMarginPerContract = 12_500m },
            Quantity = 1,
            TradeDate = tradeDate,
        },
        new()
        {
            Id = "T-005",
            Instrument = new Option { Symbol = "TSLA", Right = OptionRight.Put, Strike = 240m, Premium = 9.15m, Multiplier = 100 },
            Quantity = 0,
            TradeDate = tradeDate,
        },
    ];

    /// <summary>Runs the complete Exhaustive Domain Modeling capstone demonstration.</summary>
    public static void Run()
    {
        Console.WriteLine("═══════════════════════════════════════════════════");
        Console.WriteLine("  Theme 10 Capstone Pattern 8: Exhaustive Domain Modeling");
        Console.WriteLine("  Combining: closed records, unions, required/init,");
        Console.WriteLine("  switch expressions, property patterns");
        Console.WriteLine("═══════════════════════════════════════════════════");
        Console.WriteLine();

        BeforeExhaustiveModeling();
        WithExhaustiveModeling();

        Console.WriteLine();
        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}
