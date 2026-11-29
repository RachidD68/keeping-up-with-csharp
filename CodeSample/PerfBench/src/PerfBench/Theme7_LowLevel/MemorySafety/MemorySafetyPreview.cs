// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: Updated Memory-Safety Rules (unsafe evolution) ║
// ║  Introduced: C# 15 — PREVIEW (LangVersion=preview)       ║
// ║  Theme: 7 — Low-Level & Interop                          ║
// ╚══════════════════════════════════════════════════════════╝

namespace PerfBench.Theme7_LowLevel;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//  Feature: Updated memory-safety rules  (C# 15 preview)
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  PROBLEM
//  -------
//  In shipped C#, `unsafe` is all or nothing.  Taking the address
//  of a local, pinning an array, stackalloc-ing to a pointer and
//  sizeof(MyStruct) all need an unsafe context, although none of
//  them can touch the wrong memory.  Only a dereference can.
//
//  SOLUTION
//  --------
//  The C# 15 preview makes pointer *creation* safe and leaves only
//  the dereference (and calls to members marked `unsafe`) behind the
//  `unsafe` keyword.  A new unsafe(expression) form marks a single
//  risky read, even in a static field initializer.
//
//  WHY IT MATTERS
//  ──────────────
//  `unsafe` becomes a precise marker a reviewer can search for.
//
//  This project stays on LangVersion 15, so the preview code lives
//  in a separate file-based app, PerfBench/scripts/memory-safety.cs.
//  This demo shows the shipped-C# baseline and tells you how to run
//  the preview script.
//
//  TRY IT
//  ──────
//  1. From the PerfBench folder: dotnet run scripts/memory-safety.cs
//  2. Follow the TODOs at the bottom of that script.
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

/// <summary>
/// Shipped-C# baseline for the memory-safety preview, plus directions
/// for running the preview script that sits outside this project.
/// </summary>
public static class MemorySafetyPreviewDemo
{
    private const string ScriptPath = "scripts/memory-safety.cs";

    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — in shipped C# 15 the whole method is unsafe
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Four harmless pointer operations and one risky one, all forced
    /// into the same unsafe method.
    /// </summary>
    private static unsafe void TodayEverythingIsUnsafe()
    {
        Console.WriteLine("  BEFORE (LangVersion 15 — one `unsafe` covers every line):");
        Console.WriteLine();

        Pixel[] pixels = [new(10, 20, 30), new(40, 50, 60)];
        int count = pixels.Length;
        int* pCount = &count;               // needs unsafe today
        int* scratch = stackalloc int[4];   // needs unsafe today
        int size = sizeof(Pixel);           // needs unsafe today

        fixed (Pixel* first = pixels)       // needs unsafe today
        {
            byte* bytes = (byte*)first;
            scratch[0] = bytes[size];       // dereferences: the risky part
        }

        Console.WriteLine($"    *pCount = {*pCount}, sizeof(Pixel) = {size}, pixels[1].R = {scratch[0]}");
        Console.WriteLine("    -> Which line is dangerous?  The `unsafe` keyword cannot say.");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — what the preview script demonstrates
    // ──────────────────────────────────────────────────────────

    /// <summary>Summarises the four sections the preview script prints.</summary>
    private static void DescribePreviewScript()
    {
        Console.WriteLine($"  AFTER (C# 15 preview — {ScriptPath}):");
        Console.WriteLine();
        Console.WriteLine("    1. int* p = &counter;            safe; *p += 1 still needs unsafe { }");
        Console.WriteLine("    2. fixed / stackalloc / sizeof   safe; bytes[i] needs unsafe(bytes[i])");
        Console.WriteLine("    3. static readonly byte Midpoint = unsafe(s_table[128]);");
        Console.WriteLine("    4. calling an `unsafe` member    caller writes unsafe(ReadRed(p)), else CS9362");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: GOING DEEPER — the two switches
    // ──────────────────────────────────────────────────────────

    /// <summary>Prints the directives the script needs and how to run it.</summary>
    private static void HowToRun()
    {
        Console.WriteLine("  HOW TO RUN (from the PerfBench folder):");
        Console.WriteLine();
        Console.WriteLine($"    dotnet run {ScriptPath}");
        Console.WriteLine();
        Console.WriteLine("  The script opts in at its top; this project does not:");
        Console.WriteLine("    #:property LangVersion=preview");
        Console.WriteLine("        safe pointer creation, unsafe(expression)");
        Console.WriteLine("    #:property AllowUnsafeBlocks=true");
        Console.WriteLine("        unsafe blocks and unsafe(...) are still unsafe code");
        Console.WriteLine("    #:property Features=$(Features);updated-memory-safety-rules");
        Console.WriteLine("        requires-unsafe caller rules");
        Console.WriteLine();
        Console.WriteLine("  Without the Features switch, members with pointers in their");
        Console.WriteLine("  signature must be called from an unsafe context (CS9363).");
        Console.WriteLine();

        string? found = FindScript();
        Console.WriteLine(found is null
            ? $"    (script not found above {AppContext.BaseDirectory})"
            : $"    Script located: {found}");
        Console.WriteLine();
    }

    /// <summary>Walks up from the build output to find the preview script.</summary>
    private static string? FindScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "scripts", "memory-safety.cs");
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT
    // ──────────────────────────────────────────────────────────

    // TODO: Run the script, then remove one unsafe(...) wrapper in it
    //       and read the diagnostic the preview compiler reports.

    // TODO: Copy TodayEverythingIsUnsafe into the script's
    //       MemorySafetyDemo class and build it.  Only the dereferences
    //       fail (CS9360: bytes[size], scratch[0], *pCount), with or
    //       without the `unsafe` modifier: under the updated rules that
    //       modifier no longer makes the method body an unsafe context.

    /// <summary>Runs the memory-safety preview overview.</summary>
    public static void Run()
    {
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine("  Feature: Updated Memory-Safety Rules (C# 15 preview)");
        Console.WriteLine("──────────────────────────────────────────────────────");
        Console.WriteLine();

        TodayEverythingIsUnsafe();
        DescribePreviewScript();
        HowToRun();

        Console.WriteLine("  KEY TAKEAWAY:");
        Console.WriteLine("  Making a pointer is safe; following it is not.  The preview");
        Console.WriteLine("  moves `unsafe` from whole methods onto the exact dereference.");
        Console.WriteLine();

        Console.WriteLine("───────────────────────────────────────────────────────");
    }
}
