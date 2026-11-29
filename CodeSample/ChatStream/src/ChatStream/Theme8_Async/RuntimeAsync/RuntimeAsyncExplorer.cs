namespace ChatStream.Theme8_Async;

// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: Runtime Async (opt-in)                         ║
// ║  Introduced: .NET 11 runtime + C# 15 compiler            ║
// ║  Theme: 8 — Async, Concurrency & Streaming               ║
// ╚══════════════════════════════════════════════════════════╝

/// <summary>
/// Explains Runtime Async: with <c>runtime-async=on</c> the compiler stops
/// generating a state machine per async method and lets the .NET 11
/// runtime suspend and resume the method itself. The visible payoff is
/// a live stack (debugger, profiler, <c>new StackTrace()</c>) that shows
/// your methods instead of <c>MoveNext</c> and builder plumbing.
/// </summary>
/// <remarks>
/// ChatStream itself stays on classic async. The side-by-side comparison
/// lives in <c>ChatStream/scripts/</c>: two file-based apps that
/// <c>#:include</c> the same <see cref="StackProbe"/> source and differ by
/// one <c>#:property</c> line.
/// </remarks>
public static class RuntimeAsyncExplorerDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — Classic async (C# 5 to C# 14)
    // ──────────────────────────────────────────────────────────

    // Every async method is lowered to a <Method>d__N struct whose
    // MoveNext() holds the body, started by the method builder's Start.
    // A live stack three awaits deep therefore carries three frames per
    // method, and once a continuation resumes, the inline completion
    // chain (TrySetResult → RunContinuations → MoveNext …) piles on top.

    private static async Task ShowClassicStacksAsync()
    {
        Console.WriteLine("  BEFORE (this project — compiler-generated state machines):");
        Console.WriteLine($"    StackProbe.IsRuntimeAsync → {StackProbe.IsRuntimeAsync}");
        Console.WriteLine();

        var snapshots = await StackProbe.CaptureAllAsync();

        // Full frames for the hot path, counts for the rest.
        snapshots[0].Print(withFrames: true);
        Console.WriteLine();
        foreach (var snapshot in snapshots[1..])
        {
            snapshot.Print(withFrames: false);
        }

        var (hot, resumed) = (snapshots[0], snapshots[2]);
        Console.WriteLine();
        Console.WriteLine($"    ⚠ {hot.Frames.Count} frames to show 3 methods on the hot path");
        Console.WriteLine($"    ⚠ A resumed caller sits on {resumed.Frames.Count} frames, " +
                          $"{resumed.StateMachineFrames} of them MoveNext, the rest plumbing");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — Runtime Async (.NET 11, opt-in)
    // ──────────────────────────────────────────────────────────

    // Project-wide opt-in (net11.0 only, no EnablePreviewFeatures needed):
    //
    //   <PropertyGroup>
    //     <Features>runtime-async=on</Features>
    //   </PropertyGroup>
    //
    // The same switch in a file-based app is one directive:
    //
    //   #:property Features=runtime-async=on
    //
    // A project that inherits it from Directory.Build.props opts back
    // out by removing runtime-async=on from its own Features list:
    //   <Features>$(Features.Replace('runtime-async=on', ''))</Features>

    private static void ShowRuntimeAsyncComparison()
    {
        Console.WriteLine("  AFTER (runtime-async=on — run the two scripts side by side):");
        Console.WriteLine();
        Console.WriteLine("    cd ChatStream/scripts");
        Console.WriteLine("    dotnet run async-stack-classic.cs     # this probe, cold, classic");
        Console.WriteLine("    dotnet run async-stack-runtime.cs     # + #:property Features=runtime-async=on");
        Console.WriteLine();
        Console.WriteLine("    Measured by the scripts on .NET 11.0.0 (cold start):");
        Console.WriteLine("    Scenario                          classic   runtime-async");
        Console.WriteLine("    1. Level 3, hot path               9 frames   3 frames (0 MoveNext)");
        Console.WriteLine("    2. Level 3, after Task.Yield()     8 frames   6 frames (0 MoveNext)");
        Console.WriteLine("    3. Caller resumed after chain     32 frames   6 frames (0 MoveNext)");
        Console.WriteLine();
        Console.WriteLine("    ✓ No <Method>d__N.MoveNext or method-builder Start frames");
        Console.WriteLine("    ✓ Hot path reads Persist → Validate → Send, nothing in between");
        Console.WriteLine("    ✓ Continuations are dispatched in a loop, not nested inline");
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS / GOING DEEPER
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // The live stack is what the debugger's Call Stack window, a profiler
    // sample, and new StackTrace() all see. With runtime async it lists
    // the methods you wrote, so stepping, sampling, and logging the stack
    // stop being an exercise in filtering out MoveNext and builder frames.
    // No <Method>d__N type is emitted at all: the suspend-and-resume
    // logic moves out of your assembly's IL and into the runtime.

    // GOING DEEPER:
    // • Exception stack traces look the same either way. The runtime's
    //   formatter already printed classic MoveNext frames under the
    //   method's own name and hid the builder frames, so ex.StackTrace
    //   reads "at PersistMessageAsync / at ValidateMessageAsync /
    //   at SendMessageAsync" in both modes. Runtime async changes the
    //   LIVE stack only.
    // • After a real suspension (scenario 2) neither mode shows the
    //   suspended callers: they are not on the thread's stack, they are
    //   waiting continuations. Runtime async does not invent frames.
    // • Exact plumbing counts and frame names depend on the JIT tier.
    //   Run the probe 20,000 times first and the classic scenario 3
    //   shrinks from 32 frames to the low twenties as tier-1 code
    //   inlines runtime helpers, and AsyncMethodBuilderCore.Start may
    //   show up as AsyncTaskMethodBuilder`1.Start. "dotnet run -- --all"
    //   reaches this demo after twenty others have warmed those helpers,
    //   so it prints fewer frames than the cold script. The four
    //   MoveNext frames and the nesting never go away.
    // • The switch is per project, and the method carries the
    //   MethodImplAttributes.Async flag instead of an
    //   [AsyncStateMachine] attribute; StackProbe.IsRuntimeAsync reads it.
    // • Trap: "dotnet build -p:Features=runtime-async=on" on an
    //   already-built project is skipped by the incremental compiler and
    //   leaves the old binary in place. Add --no-incremental, or set the
    //   property in the project (or script) as the scripts here do.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add a fourth level (EncryptMessageAsync) between Validate and
    // Persist in StackProbe.cs and run both scripts again. Predict the
    // hot-path frame counts first: classic should grow by three frames
    // (MoveNext, Start, kickoff), runtime async by one.
    // Then throw from PersistMessageAsync, print ex.StackTrace in both
    // scripts, and confirm the exception traces match.

    /// <summary>Runs the complete Runtime Async demonstration.</summary>
    public static async Task RunAsync()
    {
        Console.WriteLine("╔═══ Runtime Async (.NET 11 / C# 15) ═══╗\n");

        await ShowClassicStacksAsync();
        ShowRuntimeAsyncComparison();
    }
}
