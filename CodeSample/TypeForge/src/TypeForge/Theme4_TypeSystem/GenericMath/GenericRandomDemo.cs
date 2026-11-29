namespace TypeForge.Theme4_TypeSystem;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//  Feature: Generic Random (NextInteger<T> / NextBinaryFloat<T>)
//  Introduced: .NET 11 (generic math: C# 11 / .NET 7)
//  Theme: 4 — Type System & OOP Flexibility
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  PROBLEM
//  -------
//  Generic math let DimensionCalculatorDemo write Sum<T> and
//  Average<T> once for every number type, but Random
//  stayed stuck on concrete types: Next() is int, NextInt64()
//  is long, NextDouble() is double.  A generic Sample<T>
//  had to detour through long and CreateTruncating, which
//  silently loses range for Int128, UInt128 and ulong.
//
//  SOLUTION
//  --------
//  .NET 11 adds generic overloads to Random:
//    NextInteger<T>()            where T : IBinaryInteger<T>, IMinMaxValue<T>
//    NextInteger<T>(max)         where T : IBinaryInteger<T>
//    NextInteger<T>(min, max)    where T : IBinaryInteger<T>
//    NextBinaryFloat<T>()        where T : IBinaryFloatingPointIeee754<T>
//  They slot straight into generic-math methods.
//
//  WHY IT MATTERS
//  ──────────────
//  One sampling method now covers byte through UInt128 and
//  Half through double, with the full range of each type.
//
//  TRY IT
//  ──────
//  1. Write Shuffle<T>(Span<T>) using NextInteger<int>(i + 1).
//  2. Sample Dimension<Half> values with NextBinaryFloat<Half>().
//  3. Give RollDice<T> a Random parameter so a test can seed it.
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

/// <summary>
/// Demonstrates generic random sampling with INumber-family constraints.
/// </summary>
public static class GenericRandomDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — detour through long (.NET 7–10)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Before: borrow NextInt64 and convert.  Works for int, but a
    /// max above long.MaxValue (UInt128, Int128) cannot be expressed.
    /// </summary>
    private static T LegacyNext<T>(T maxExclusive) where T : IBinaryInteger<T> =>
        T.CreateTruncating(Random.Shared.NextInt64(long.CreateSaturating(maxExclusive)));

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — generic Random overloads (.NET 11)
    // ──────────────────────────────────────────────────────────

    /// <summary>Rolls <paramref name="count"/> dice with any integer type.</summary>
    private static T[] RollDice<T>(int count, T sides) where T : IBinaryInteger<T>
    {
        var rolls = new T[count];
        for (int i = 0; i < count; i++)
            rolls[i] = Random.Shared.NextInteger(T.One, sides + T.One); // [1, sides]
        return rolls;
    }

    /// <summary>A value in [0, T.MaxValue] for any bounded integer type.</summary>
    private static T AnyNonNegative<T>() where T : IBinaryInteger<T>, IMinMaxValue<T> =>
        Random.Shared.NextInteger<T>();

    /// <summary>Adds noise in [-spread, +spread) to a floating-point value.</summary>
    private static T Jitter<T>(T value, T spread) where T : IBinaryFloatingPointIeee754<T>
    {
        T unit = Random.Shared.NextBinaryFloat<T>();      // [0, 1)
        T two = T.One + T.One;
        return value + ((unit * two) - T.One) * spread;
    }

    /// <summary>Generic math end to end: random Dimension&lt;T&gt; values.</summary>
    private static Dimension<T> RandomDimension<T>(T min, T max, string unit)
        where T : IBinaryInteger<T> =>
        new(Random.Shared.NextInteger(min, max), unit);

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Random was one of the most common APIs that forced generic-math
    // code back to concrete types.  With NextInteger<T> the constraint
    // IBinaryInteger<T> is all a sampler needs, and Int128/UInt128
    // get their full range instead of being clipped to long.

    // GOING DEEPER:
    // - Ranges match the classic API: NextInteger(max) is [0, max)
    //   and NextInteger(min, max) is [min, max).  A negative max
    //   throws ArgumentOutOfRangeException, like Next(-1).
    // - The parameterless NextInteger<T>() needs IMinMaxValue<T> as
    //   well, because it samples up to T.MaxValue.  It returns
    //   non-negative values even for signed types.
    // - NextBinaryFloat<T>() is [0, 1) for Half, float and double.
    // - These are instance methods on Random, so they work on any
    //   instance: Random.Shared for throwaway values, new Random(seed)
    //   when a test or a book listing needs the same numbers twice.
    // - Random is not cryptographically secure.  For tokens and
    //   keys, use RandomNumberGenerator.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Write a generic Shuffle<T>(Span<T> items) (Fisher-Yates)
    // that uses Random.Shared.NextInteger(i + 1).  Then compare it with
    // the built-in Random.Shared.Shuffle(items).

    public static void Run()
    {
        Console.WriteLine("╔═══ Generic Random (.NET 11) ═══╗\n");
        Console.WriteLine("  (Random.Shared is unseeded: values differ on every run.)\n");

        // ── 1. Before: detour through long ───────────────────
        Console.WriteLine("── Before: NextInt64 + CreateTruncating ──");
        Console.WriteLine($"  LegacyNext<int>(100)         → {LegacyNext(100)}");
        Console.WriteLine($"  LegacyNext<UInt128>(2^100)   → capped at long.MaxValue: {LegacyNext(UInt128.One << 100) <= (UInt128)long.MaxValue}");

        // ── 2. One method, many integer types ────────────────
        Console.WriteLine("\n── RollDice<T> with NextInteger(min, max) ──");
        Console.WriteLine($"  byte    d6  → [{string.Join(", ", RollDice<byte>(5, 6))}]");
        Console.WriteLine($"  int     d20 → [{string.Join(", ", RollDice(5, 20))}]");
        Console.WriteLine($"  Int128  d100 → [{string.Join(", ", RollDice<Int128>(5, 100))}]");

        // ── 3. Full-range sampling ───────────────────────────
        Console.WriteLine("\n── Full Range: NextInteger<T>() ──");
        Console.WriteLine($"  sbyte   → {AnyNonNegative<sbyte>()}");
        Console.WriteLine($"  ushort  → {AnyNonNegative<ushort>()}");
        Console.WriteLine($"  UInt128 → {AnyNonNegative<UInt128>()}");

        // ── 4. Floating point ────────────────────────────────
        Console.WriteLine("\n── Jitter<T> with NextBinaryFloat<T>() ──");
        Console.WriteLine($"  Half    10 ± 0.5  → {Jitter((Half)10, (Half)0.5)}");
        Console.WriteLine($"  float   10 ± 0.5  → {Jitter(10f, 0.5f):F4}");
        Console.WriteLine($"  double  10 ± 0.5  → {Jitter(10.0, 0.5):F6}");

        // ── 5. Dimension<T> ──────────────────────────────────
        Console.WriteLine("\n── Random Dimension<T> ──");
        Console.WriteLine($"  Dimension<int>   → {RandomDimension(100, 200, "px")}");
        Console.WriteLine($"  Dimension<long>  → {RandomDimension(1_000_000L, 2_000_000L, "mm")}");

        // ── 6. Repeatable output ─────────────────────────────
        Console.WriteLine("\n── Seeded and Repeatable ──");
        var first = new Random(2026).NextInteger<long>(1_000_000);
        var second = new Random(2026).NextInteger<long>(1_000_000);
        Console.WriteLine($"  new Random(2026).NextInteger<long>(1_000_000) → {first}, again → {second}");

        // ── 7. Key insight ───────────────────────────────────
        Console.WriteLine("\n── Key Insight ──");
        Console.WriteLine("  Random.NextInteger<T> and NextBinaryFloat<T> let generic-math");
        Console.WriteLine("  code sample any binary integer or IEEE float type, full range.");
    }
}
