// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: Updated Memory-Safety Rules (unsafe evolution) ║
// ║  Introduced: C# 15 — PREVIEW (LangVersion=preview)       ║
// ║  Theme: 7 — Low-Level & Interop                          ║
// ╚══════════════════════════════════════════════════════════╝
//
//  RUN IT (from the PerfBench folder):
//      dotnet run scripts/memory-safety.cs
//
//  This is a file-based app. It is NOT part of PerfBench.csproj
//  (which stays on LangVersion 15), so the preview switches below
//  cannot leak into the rest of the companion code.
//
//  PREVIEW, NOT SHIPPED C# 15
//  --------------------------
//  The updated memory-safety rules are a preview feature on the
//  .NET 11 SDK.  With LangVersion 15 the compiler rejects this file
//  with CS8652: "The feature 'updated memory safety rules' is
//  currently in Preview and *unsupported*."  Two switches turn on
//  two different halves of the feature:
//
//    LangVersion=preview
//        Pointer *creation* becomes safe: &local, fixed,
//        stackalloc-to-pointer and sizeof need no unsafe context.
//        Dereferencing still does, and unsafe(expression) is allowed.
//
//    Features=updated-memory-safety-rules
//        The new requires-unsafe CALLER rules: a member marked
//        `unsafe` makes its callers opt in (CS9362), while a member
//        that merely has pointers in its signature does not.
//        Without this switch the compiler keeps a compatibility rule
//        instead: any member with pointers in its signature must be
//        called from an unsafe context (CS9363).
//
//  AllowUnsafeBlocks=true is still required: the unsafe blocks and
//  unsafe(...) expressions below are unsafe code.
//
//  Verified on SDK 11.0.100.  Preview syntax can change before it
//  ships in a later C# version.

#:property LangVersion=preview
#:property AllowUnsafeBlocks=true
#:property Features=$(Features);updated-memory-safety-rules
#:property TreatWarningsAsErrors=true

using System.Runtime.InteropServices;

MemorySafetyDemo.Run();

/// <summary>A 32-bit RGBA pixel: unmanaged, so it can live behind a pointer.</summary>
public readonly record struct Pixel(byte R, byte G, byte B, byte A = 255);

/// <summary>
/// Shows which pointer operations the updated memory-safety rules
/// treat as safe, and which ones still need an explicit unsafe context.
/// </summary>
public static class MemorySafetyDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — `unsafe` was all or nothing
    // ──────────────────────────────────────────────────────────
    //
    //  Up to C# 15, every pointer line here needs an unsafe
    //  context, even though only one of them can corrupt memory:
    //
    //      static unsafe void Brighten(Pixel[] pixels)
    //      {
    //          int count = pixels.Length;
    //          int* pCount = &count;          // just an address
    //          int* scratch = stackalloc int[4];
    //          int size = sizeof(Pixel);      // just a number
    //          fixed (Pixel* p = pixels)      // just pinning
    //          {
    //              p->R = 255;                // <- the only risky line
    //          }
    //      }
    //
    //  Taking an address, pinning, allocating on the stack and asking
    //  for a size cannot read or write the wrong memory.  Only
    //  following the pointer (*p, p->X, p[i]) can.  Marking the whole
    //  method `unsafe` hides that one line among the harmless ones.

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — pointers are safe, dereferencing is not
    // ──────────────────────────────────────────────────────────

    /// <summary>&amp;local with no unsafe context; the write through it needs one.</summary>
    private static void AddressOfLocal()
    {
        Console.WriteLine("  1. &local (no unsafe context):");

        int counter = 41;
        int* p = &counter;                  // safe: only an address
        bool hasAddress = p != null;        // safe: comparing pointers

        // Console.WriteLine(*p);           // error CS9360: This operation
        //                                  // may only be used in an unsafe context
        unsafe
        {
            *p += 1;                        // dereference: still unsafe
        }

        Console.WriteLine($"    p != null              -> {hasAddress}");
        Console.WriteLine($"    after *p += 1          -> counter = {counter}");
        Console.WriteLine();
    }

    /// <summary>fixed, stackalloc-to-pointer and sizeof, all outside an unsafe context.</summary>
    private static void FixedStackallocSizeof()
    {
        Console.WriteLine("  2. fixed, stackalloc and sizeof (no unsafe context):");

        Pixel[] pixels = [new(10, 20, 30, 255), new(40, 50, 60, 255)];
        int pixelSize = sizeof(Pixel);      // safe: user struct, no Unsafe.SizeOf
        int* scratch = stackalloc int[4];   // safe: stackalloc straight to a pointer

        fixed (Pixel* first = pixels)       // safe: pinning the array
        {
            byte* bytes = (byte*)first;     // safe: pointer conversion

            // Reading through the pointer is the risky part, so it is
            // the only part that says so.
            byte secondRed = unsafe(bytes[pixelSize]);
            Console.WriteLine($"    sizeof(Pixel)          -> {pixelSize} bytes");
            Console.WriteLine($"    bytes[sizeof(Pixel)]   -> {secondRed} (pixels[1].R)");
        }

        unsafe
        {
            for (int i = 0; i < 4; i++)
                scratch[i] = i * i;
        }
        Console.WriteLine($"    scratch[3]             -> {unsafe(scratch[3])}");
        Console.WriteLine();
    }

    /// <summary>A static field initializer that dereferences through unsafe(expression).</summary>
    private static void StaticFieldInitializer()
    {
        Console.WriteLine("  3. unsafe(expression) in a static field initializer:");
        Console.WriteLine($"    GammaTable.Midpoint    -> {GammaTable.Midpoint}  (gamma 2.2 of 128)");
        Console.WriteLine($"    GammaTable.White       -> {GammaTable.White}");
        Console.WriteLine();
    }

    /// <summary>The requires-unsafe caller rules (needs updated-memory-safety-rules).</summary>
    private static void RequiresUnsafeCallers()
    {
        Console.WriteLine("  4. Requires-unsafe callers (Features=updated-memory-safety-rules):");

        var pixel = new Pixel(200, 100, 50, 255);
        Pixel* p = &pixel;

        bool isNull = PixelPointers.IsNull(p);           // pointer in signature: still safe
        // byte red = PixelPointers.ReadRed(p);          // error CS9362: must be used in an
        //                                               // unsafe context because it is
        //                                               // marked as 'unsafe'
        byte red = unsafe(PixelPointers.ReadRed(p));     // the caller opts in

        Console.WriteLine($"    IsNull(&pixel)         -> {isNull}");
        Console.WriteLine($"    ReadRed(&pixel)        -> {red}");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────
    //
    //  The word `unsafe` now marks the exact place where a bad pointer
    //  can hurt you: the dereference, and the call into a member whose
    //  author said "callers must think about this".  A reviewer can
    //  search for `unsafe` and find every risky read and write, instead
    //  of every method that happens to mention a pointer.

    // GOING DEEPER (all verified on SDK 11.0.100 with both switches on):
    //  - `unsafe` on a member no longer makes its BODY an unsafe
    //    context.  ReadRed below still needs unsafe(...) around
    //    pixel->R, or the compiler reports CS9360.
    //  - `unsafe` on a type is an error, CS9377: "The 'unsafe' modifier
    //    does not have any effect here under the current memory safety
    //    rules."  Mark members, not classes.
    //  - An extern member must say which it is, CS9389: "'extern'
    //    member must be marked 'unsafe' or 'safe'."  `safe` is a new
    //    modifier for exactly this, e.g.
    //        [DllImport("kernel32")] static safe extern ulong GetTickCount64();
    //  - Without Features=updated-memory-safety-rules, the calls to
    //    IsNull and GammaTable.Build() are rejected with CS9363 ("has
    //    pointers in its signature").  ReadRed's caller still has to
    //    opt in, but for that reason, not because ReadRed is marked
    //    `unsafe`: the compatibility rule looks at pointer types in the
    //    signature and ignores the modifier.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT
    // ──────────────────────────────────────────────────────────

    // TODO: Remove unsafe(...) around PixelPointers.ReadRed(p) and read
    //       the CS9362 error.  Then delete the Features line at the top:
    //       that error becomes CS9363, and CS9363 also appears on the
    //       IsNull and GammaTable.Build() calls, which merely have
    //       pointers in their signatures.

    // TODO: Change #:property LangVersion=preview to 15.  The build
    //       fails with CS8652 ("'updated memory safety rules' is
    //       currently in Preview"): LangVersion 15 has none of this.

    /// <summary>Runs the memory-safety preview demonstration.</summary>
    public static void Run()
    {
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine("  Feature: Updated Memory-Safety Rules (C# 15 preview)");
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine();

        AddressOfLocal();
        FixedStackallocSizeof();
        StaticFieldInitializer();
        RequiresUnsafeCallers();

        Console.WriteLine("  KEY TAKEAWAY:");
        Console.WriteLine("  Making a pointer is safe; following it is not.  Under the");
        Console.WriteLine("  updated rules `unsafe` marks only the dereference and the");
        Console.WriteLine("  calls whose authors asked callers to opt in.");
        Console.WriteLine();

        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}

/// <summary>
/// A 256-entry gamma-correction table in native memory, read from
/// static field initializers.
/// </summary>
internal static class GammaTable
{
    // Holding a pointer in a static field: safe.  The table lives for
    // the whole process, so it is never freed.
    private static readonly byte* s_table = Build();

    // Before, a dereference here forced `unsafe` onto the field or the
    // whole class.  Now one unsafe(...) expression marks the exact read.
    public static readonly byte Midpoint = unsafe(s_table[128]);
    public static readonly byte White = unsafe(s_table[255]);

    private static byte* Build()
    {
        var table = (byte*)NativeMemory.Alloc(256);
        for (int i = 0; i < 256; i++)
        {
            var corrected = (byte)Math.Round(255 * Math.Pow(i / 255.0, 1 / 2.2));
            unsafe { table[i] = corrected; }
        }
        return table;
    }
}

/// <summary>Two pointer-taking members: one safe to call, one that asks callers to opt in.</summary>
internal static class PixelPointers
{
    // Pointers in the signature, but nothing is dereferenced:
    // callers need no unsafe context.
    public static bool IsNull(Pixel* pixel) => pixel == null;

    // `unsafe` on the member = "callers must opt in" (requires-unsafe).
    // It does not make this body an unsafe context, hence unsafe(...).
    public static unsafe byte ReadRed(Pixel* pixel) => unsafe(pixel->R);
}
