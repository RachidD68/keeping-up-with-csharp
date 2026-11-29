using System.Reflection;
using System.Runtime.Versioning;

namespace TypeForge.Theme4_TypeSystem;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//  Feature: Static Interface Helpers on Any Target Framework
//  Introduced: C# 15 (static interface members: C# 8)
//  Theme: 4 — Type System & OOP Flexibility
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  PROBLEM
//  -------
//  C# 8 allowed static members in interfaces, but only when
//  the target runtime supported default interface methods.
//  A library that also targets netstandard2.0 or .NET
//  Framework could not use them, so its helpers lived in a
//  companion static class: IMeasurement + MeasurementHelpers,
//  IEnumerable<T> + Enumerable.  Two names for one concept.
//
//  SOLUTION
//  --------
//  C# 15 compiles NON-VIRTUAL static members (methods,
//  properties, fields, constants, static constructors) on
//  any target framework.  They are plain static methods in
//  metadata and need nothing new from the runtime.
//
//  WHY IT MATTERS
//  ──────────────
//  Multi-targeted libraries can put helpers where callers
//  look for them: IMeasurement.ToMeters(...).  The
//  companion class disappears.
//
//  TRY IT
//  ──────
//  1. Add `static IMeasurement Parse(string text)` to IMeasurement.
//  2. Add a static field cache and a static constructor.
//  3. Build TypeForge.Measurements with -p:LangVersion=14.
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  IMeasurement itself is in src/TypeForge.Measurements/IMeasurement.cs,
//  a netstandard2.0 library.  That is the point: on net11.0 the
//  same interface already compiled under C# 8 rules, so only an
//  old target framework shows what C# 15 changed.

/// <summary>A simple distance that implements <see cref="IMeasurement"/>.</summary>
public readonly record struct Distance(double Value, string Unit) : IMeasurement
{
    public override string ToString() => $"{Value} {Unit}";
}

/// <summary>
/// Demonstrates non-virtual static helper members on an interface.
/// </summary>
public static class StaticInterfaceHelpersDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — the companion static class
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Before: on netstandard2.0 / .NET Framework the helpers could
    /// not live on the interface, so they lived next to it.
    /// </summary>
    private static class MeasurementHelpers
    {
        public static double ToMeters(IMeasurement measurement) =>
            measurement.Unit switch
            {
                "m" => measurement.Value,
                "cm" => measurement.Value / 100,
                "ft" => measurement.Value * 0.3048,
                "in" => measurement.Value * 0.0254,
                _ => throw new ArgumentException($"Unknown unit '{measurement.Unit}'."),
            };
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — helpers on the interface (C# 15)
    // ──────────────────────────────────────────────────────────

    // See IMeasurement (TypeForge.Measurements, netstandard2.0):
    // ToMeters, Longest, KnownUnits and MetersPerFoot are all
    // non-virtual statics.  Callers write IMeasurement.ToMeters(d);
    // there is no second type to find.

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Discoverability.  Type "IMeasurement." and IntelliSense shows
    // the helpers.  A library that multi-targets net11.0 and
    // netstandard2.0 no longer has to choose between a clean API
    // and its oldest consumers.

    // GOING DEEPER:
    // - What changed: a non-virtual static member is an ordinary
    //   static method (or field) that happens to sit on an interface
    //   type.  The .NET Framework CLR always allowed that in IL; only
    //   the C# compiler refused, because it tied all interface
    //   members to the C# 8 "default interface methods" feature.
    //   C# 15 drops that tie for non-virtual statics.
    // - Checked on SDK 11.0.100: this solution builds IMeasurement
    //   for netstandard2.0.  Static methods, properties, fields,
    //   constants and a static constructor all compile there, and a
    //   net48 console app calls them on the .NET Framework 4.8 CLR.
    //   With LangVersion 14 the same code fails with CS9327.
    // - What STILL needs runtime support:
    //     instance default methods  → .NET Core 3.0+ (else CS8701)
    //     static abstract members   → .NET 7+        (else CS8919)
    //     static virtual members    → .NET 7+        (else CS8919)
    //   Those are dispatched through the implementing type, which
    //   is exactly what the old runtimes cannot do.
    // - Static interface members are not inherited: Distance.ToMeters
    //   does not exist, and d.ToMeters() does not compile.  Always
    //   call through the interface name.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add `static IMeasurement Parse(string text)` to IMeasurement
    // that accepts "12 ft" or "3.5 m" and returns a Distance.  Then
    // delete MeasurementHelpers and fix the one call site that breaks.

    public static void Run()
    {
        Console.WriteLine("╔═══ Static Interface Helpers (C# 15) ═══╗\n");

        Distance[] distances =
        [
            new(100, "m"),
            new(250, "ft"),
            new(3000, "in"),
            new(9000, "cm"),
        ];

        // ── 1. Before: companion static class ────────────────
        Console.WriteLine("── Before: Companion Static Class ──");
        foreach (var d in distances)
            Console.WriteLine($"  MeasurementHelpers.ToMeters({d,-8}) = {MeasurementHelpers.ToMeters(d),8:F2} m");

        // ── 2. After: helpers on the interface ───────────────
        Console.WriteLine("\n── After: Static Members on IMeasurement ──");
        foreach (var d in distances)
            Console.WriteLine($"  IMeasurement.ToMeters({d,-8}) = {IMeasurement.ToMeters(d),8:F2} m");

        Console.WriteLine($"  IMeasurement.ToMeters(6, \"ft\") = {IMeasurement.ToMeters(6, "ft"):F4} m");
        Console.WriteLine($"  IMeasurement.MetersPerFoot     = {IMeasurement.MetersPerFoot}");
        Console.WriteLine($"  IMeasurement.KnownUnits        = [{string.Join(", ", IMeasurement.KnownUnits)}]");

        IMeasurement longest = IMeasurement.Longest([.. distances]);
        Console.WriteLine($"  IMeasurement.Longest(...)      = {longest}");

        // ── 3. Target framework support ──────────────────────
        var built = typeof(IMeasurement).Assembly
            .GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName;
        Console.WriteLine($"\n  IMeasurement was compiled for: {built}");

        Console.WriteLine("\n── What Compiles on netstandard2.0 / net48 (C# 15) ──");
        Console.WriteLine("  static method / property / field   ✓");
        Console.WriteLine("  const, static constructor          ✓");
        Console.WriteLine("  instance default method            ✗ CS8701 (needs runtime DIM)");
        Console.WriteLine("  static abstract / static virtual   ✗ CS8919 (needs runtime support)");

        // ── 4. Key insight ───────────────────────────────────
        Console.WriteLine("\n── Key Insight ──");
        Console.WriteLine("  Non-virtual statics are just static methods on a type.");
        Console.WriteLine("  C# 15 stops pretending they need a new runtime,");
        Console.WriteLine("  so the companion \"Helpers\" class can go.");
    }
}
