namespace TypeForge.Theme4_TypeSystem;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//  Feature: Closed Hierarchies (the closed modifier)
//  Introduced: C# 15
//  Theme: 4 — Type System & OOP Flexibility
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  PROBLEM
//  -------
//  Sealing every leaf of a hierarchy does not close the
//  hierarchy: the abstract base stays open, so the compiler
//  must assume an unknown subtype can arrive.  Every switch
//  over the base needs a discard arm (see TypeNodeWalkerDemo),
//  and that arm also swallows the case you forgot to add.
//
//  SOLUTION
//  --------
//  Mark the base `closed`.  Its direct subtypes must live in
//  the same assembly, so the compiler knows the full list of
//  cases and accepts a switch with no default arm.  Add a
//  case later and every such switch stops compiling.
//
//  WHY IT MATTERS
//  ──────────────
//  The discard arm moves from "required noise" to "never
//  needed".  Missing cases become compile errors instead of
//  ArgumentExceptions at 2 a.m.
//
//  TRY IT
//  ──────
//  1. Add `public sealed record Ellipse(double A, double B) : Shape;`
//     and watch Area and Describe fail with CS8509.
//  2. Try `public closed abstract record Shape;` (CS9384) and
//     `public sealed closed record Shape;` (CS9381).
//  3. Convert TypeNode to a closed record and delete the
//     discard arms in TypeNodeWalkerDemo.
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

/// <summary>
/// Demonstrates C# 15 closed hierarchies with an exhaustive,
/// default-free switch over a closed record.
/// </summary>
public static class ClosedShapeDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — sealed leaves, open base (C# 9–14)
    // ──────────────────────────────────────────────────────────

    /// <summary>Open base: any assembly may derive from it.</summary>
    public abstract record LegacyShape;

    /// <summary>Sealed leaf of the open hierarchy.</summary>
    public sealed record LegacyCircle(double Radius) : LegacyShape;

    /// <summary>Sealed leaf of the open hierarchy.</summary>
    public sealed record LegacySquare(double Side) : LegacyShape;

    /// <summary>
    /// Without the discard arm this is CS8509, even though both
    /// leaves are sealed: LegacyShape itself is still open.
    /// </summary>
    private static double LegacyArea(LegacyShape shape) => shape switch
    {
        LegacyCircle c => Math.PI * c.Radius * c.Radius,
        LegacySquare s => s.Side * s.Side,
        _ => throw new ArgumentException($"Unknown shape: {shape.GetType().Name}")
    };

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — a closed record hierarchy (C# 15)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Closed base. Implicitly abstract, so it is never written
    /// `closed abstract`, and it can never be `sealed` or `static`.
    /// </summary>
    public closed record Shape;

    /// <summary>A circle case of the closed Shape hierarchy.</summary>
    public sealed record Circle(double Radius) : Shape;

    /// <summary>A rectangle case of the closed Shape hierarchy.</summary>
    public sealed record Rectangle(double Width, double Height) : Shape;

    /// <summary>A triangle case of the closed Shape hierarchy.</summary>
    public sealed record Triangle(double A, double B, double C) : Shape;

    /// <summary>
    /// A case that is deliberately left open: `closed` is not
    /// transitive, so RegularPolygon accepts new subtypes.
    /// </summary>
    public record RegularPolygon(int Sides, double SideLength) : Shape;

    /// <summary>A subtype of the open RegularPolygon case.</summary>
    public sealed record Hexagon(double SideLength) : RegularPolygon(6, SideLength);

    /// <summary>
    /// Exhaustive with no discard: the compiler knows Shape has
    /// exactly four direct cases.  The RegularPolygon arm covers
    /// Hexagon and any polygon added later.
    /// </summary>
    public static double Area(Shape shape) => shape switch
    {
        Circle c => Math.PI * c.Radius * c.Radius,
        Rectangle r => r.Width * r.Height,
        Triangle t => Heron(t),
        RegularPolygon p =>
            p.Sides * p.SideLength * p.SideLength / (4 * Math.Tan(Math.PI / p.Sides)),
    };

    /// <summary>
    /// A nullable input needs a null arm; the closed cases are
    /// still covered without a discard.
    /// </summary>
    public static string Describe(Shape? shape) => shape switch
    {
        null => "no shape",
        Circle(var radius) => $"circle r={radius}",
        Rectangle(var w, var h) => $"rectangle {w}x{h}",
        Triangle(var a, var b, var c) => $"triangle {a}/{b}/{c}",
        RegularPolygon p => $"{PolygonName(p)} side={p.SideLength}",
    };

    /// <summary>
    /// Non-transitivity in action: RegularPolygon is open, so a
    /// switch over it still needs a discard arm.
    /// </summary>
    private static string PolygonName(RegularPolygon polygon) => polygon switch
    {
        Hexagon => "hexagon",
        _ => $"{polygon.Sides}-gon",
    };

    private static double Heron(Triangle t)
    {
        var s = (t.A + t.B + t.C) / 2;
        return Math.Sqrt(s * (s - t.A) * (s - t.B) * (s - t.C));
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // In STEP 1 the discard arm is a lie the compiler forces on
    // you.  Add LegacyTriangle and LegacyArea still compiles; the
    // first sign of trouble is the ArgumentException at runtime.
    // In STEP 2 adding Ellipse breaks Area and Describe at build
    // time with CS8509 ("the pattern 'Ellipse' is not covered").
    // With TreatWarningsAsErrors, as in this project, that is an
    // error and the build stops.

    // GOING DEEPER:
    // - `closed` is a contextual class modifier.  A closed type is
    //   implicitly abstract: `closed abstract` is CS9384, and
    //   `sealed closed` / `static closed` is CS9381.
    // - Direct subtypes must be in the same assembly.  Deriving
    //   from a closed type in another assembly is CS9382.
    // - `closed` is not transitive.  RegularPolygon above is an
    //   ordinary open record, so other code (even another
    //   assembly) may derive from it, and switches over it keep
    //   their discard.  Mark a case `closed` or `sealed` if you
    //   want it shut as well.
    // - Exhaustiveness covers types, not null.  For a `Shape?`
    //   input, add a `null` arm as Describe does; without it the
    //   compiler warns CS8655 and a null throws
    //   SwitchExpressionException.  A non-nullable `Shape` input
    //   gets no warning, so a null passed in by nullable-oblivious
    //   code still throws there.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add `public sealed record Ellipse(double A, double B) : Shape;`
    // Build and read the two CS8509 errors, then add the arms.
    // Finally, add Pentagon : RegularPolygon and note that nothing
    // breaks, because RegularPolygon is open.

    public static void Run()
    {
        Console.WriteLine("╔═══ Closed Hierarchies (C# 15) ═══╗\n");

        // ── 1. Before: sealed leaves + discard ───────────────
        Console.WriteLine("── Before: Sealed Leaves, Open Base ──");
        LegacyShape[] legacy = [new LegacyCircle(1), new LegacySquare(2)];
        foreach (var shape in legacy)
            Console.WriteLine($"  {shape.GetType().Name,-14} area {LegacyArea(shape):F2}");
        Console.WriteLine("  The `_ => throw` arm is mandatory: LegacyShape is open.");

        // ── 2. After: closed record, no default arm ──────────
        Console.WriteLine("\n── After: closed record Shape ──");
        Shape[] shapes =
        [
            new Circle(1),
            new Rectangle(3, 4),
            new Triangle(3, 4, 5),
            new RegularPolygon(5, 2),
            new Hexagon(2),
        ];
        foreach (var shape in shapes)
            Console.WriteLine($"  {Describe(shape),-24} area {Area(shape):F2}");

        // ── 3. The null arm ──────────────────────────────────
        Console.WriteLine("\n── Nullable Input ──");
        Shape? missing = null;
        Console.WriteLine($"  Describe(null)  → {Describe(missing)}");

        // ── 4. Rules the compiler enforces ───────────────────
        Console.WriteLine("\n── Compiler Rules ──");
        Console.WriteLine("  closed record Shape;            ✓ implicitly abstract");
        Console.WriteLine("  closed abstract record Shape;   ✗ CS9384");
        Console.WriteLine("  sealed closed record Shape;     ✗ CS9381");
        Console.WriteLine("  record Hack : Shape (other dll) ✗ CS9382");
        Console.WriteLine("  new case, no new switch arm     ✗ CS8509 (warning; error with TreatWarningsAsErrors)");

        // ── 5. Key insight ───────────────────────────────────
        Console.WriteLine("\n── Key Insight ──");
        Console.WriteLine("  closed turns \"I hope I handled every case\" into");
        Console.WriteLine("  \"the build proves I did\".  It is not transitive:");
        Console.WriteLine("  RegularPolygon stays open, so Hexagon needs no change here.");
    }
}
