using System.Diagnostics;
using System.Reflection;

namespace ChatStream.Theme8_Async;

// ╔══════════════════════════════════════════════════════════╗
// ║  Shared probe: live stack traces three awaits deep       ║
// ║                                                          ║
// ║  Compiled twice from ONE source file:                    ║
// ║  • inside ChatStream.csproj (classic async lowering)     ║
// ║  • by ChatStream/scripts/async-stack-*.cs through        ║
// ║    #:include, once with runtime-async=on                 ║
// ║                                                          ║
// ║  Keep this file self-contained: the scripts do not see   ║
// ║  the project's GlobalUsings.cs or its domain models.     ║
// ╚══════════════════════════════════════════════════════════╝

/// <summary>
/// A three-level async call chain (send → validate → persist) that
/// captures the live stack with <see cref="StackTrace"/> at the bottom.
/// </summary>
public static class StackProbe
{
    /// <summary>
    /// True when this assembly was compiled with
    /// <c>&lt;Features&gt;runtime-async=on&lt;/Features&gt;</c>: the compiler
    /// then marks async methods with <see cref="MethodImplAttributes.Async"/>
    /// instead of generating a state machine type.
    /// </summary>
    public static bool IsRuntimeAsync =>
        typeof(StackProbe).GetMethod(nameof(SendMessageAsync))!
            .MethodImplementationFlags.HasFlag(MethodImplAttributes.Async);

    // ── The call chain: three awaits deep ────────────────────

    /// <summary>Level 1. Awaits level 2.</summary>
    public static async Task<StackSnapshot> SendMessageAsync(bool suspend)
    {
        if (suspend) await Task.Yield();
        return await ValidateMessageAsync(suspend);
    }

    /// <summary>Level 2. Awaits level 3.</summary>
    private static async Task<StackSnapshot> ValidateMessageAsync(bool suspend)
    {
        if (suspend) await Task.Yield();
        return await PersistMessageAsync(suspend);
    }

    /// <summary>Level 3. Captures the live stack.</summary>
    private static async Task<StackSnapshot> PersistMessageAsync(bool suspend)
    {
        if (suspend) await Task.Yield();
        return StackSnapshot.Capture(suspend
            ? "2. Inside level 3, after a real suspension"
            : "1. Inside level 3, hot path (no suspension)");
    }

    /// <summary>
    /// The caller's view: awaits the whole chain (which suspends), then
    /// captures the stack on the thread that resumed this method.
    /// </summary>
    public static async Task<StackSnapshot> DeliverAndAcknowledgeAsync()
    {
        await SendMessageAsync(suspend: true);
        return StackSnapshot.Capture("3. In the caller, resumed after the chain completed");
    }

    // ── Reporting ────────────────────────────────────────────

    /// <summary>Runs all three scenarios.</summary>
    public static async Task<StackSnapshot[]> CaptureAllAsync() =>
    [
        await SendMessageAsync(suspend: false),
        await SendMessageAsync(suspend: true),
        await DeliverAndAcknowledgeAsync(),
    ];

    /// <summary>Entry point for the two scripts: prints every scenario in full.</summary>
    public static async Task PrintReportAsync()
    {
        var mode = IsRuntimeAsync
            ? "runtime async   (<Features>runtime-async=on</Features>)"
            : "classic async   (compiler-generated state machines)";

        Console.WriteLine("╔═══ Live stack, three awaits deep ═══╗");
        Console.WriteLine($"  Compiled as : {mode}");
        Console.WriteLine($"  Runtime     : .NET {Environment.Version}");
        Console.WriteLine();

        foreach (var snapshot in await CaptureAllAsync())
        {
            snapshot.Print(withFrames: true);
            Console.WriteLine();
        }
    }
}

/// <summary>One captured live stack, innermost frame first.</summary>
/// <param name="Scenario">What the chain was doing when the stack was captured.</param>
/// <param name="Frames">Frames as <c>DeclaringType.Method</c>.</param>
public sealed record StackSnapshot(string Scenario, IReadOnlyList<string> Frames)
{
    private const string ProbeType = "ChatStream.Theme8_Async.StackProbe";

    /// <summary>The probe's own async methods (not their state machines).</summary>
    public int ProbeMethodFrames => Frames.Count(f => f.StartsWith(ProbeType + ".", StringComparison.Ordinal));

    /// <summary>Compiler-generated <c>&lt;Method&gt;d__N.MoveNext</c> frames.</summary>
    public int StateMachineFrames => Frames.Count(f =>
        f.Contains(">d__", StringComparison.Ordinal) && f.EndsWith(".MoveNext", StringComparison.Ordinal));

    /// <summary>Builder, state-machine box, Task and ExecutionContext plumbing.</summary>
    public int PlumbingFrames => Frames.Count(f =>
        f.StartsWith("System.Runtime.CompilerServices.", StringComparison.Ordinal) ||
        f.StartsWith("System.Threading.Tasks.", StringComparison.Ordinal) ||
        f.StartsWith("System.Threading.ExecutionContext.", StringComparison.Ordinal));

    /// <summary>
    /// Captures the caller's live stack. Frames outside the probe (the script's
    /// Main, or the demo runner) are cut so both builds count the same thing.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static StackSnapshot Capture(string scenario)
    {
        string[] frames =
        [
            .. new StackTrace(skipFrames: 1, fNeedFileInfo: false)
                .GetFrames()
                .Select(f => DiagnosticMethodInfo.Create(f) is { } m
                    ? $"{m.DeclaringTypeName}.{m.Name}"
                    : "<unknown>"),
        ];

        // Stop at the outermost call into the probe, when one is on the stack.
        var entry = Array.LastIndexOf(frames, ProbeType + "." + nameof(StackProbe.SendMessageAsync));
        return new StackSnapshot(scenario, entry >= 0 ? frames[..(entry + 1)] : frames);
    }

    /// <summary>Prints the counts and, optionally, every frame.</summary>
    public void Print(bool withFrames)
    {
        Console.WriteLine($"  ── {Scenario} ──");
        Console.WriteLine(
            $"     {Frames.Count} frames: {ProbeMethodFrames} probe method, " +
            $"{StateMachineFrames} MoveNext, {PlumbingFrames} async plumbing");

        if (!withFrames) return;

        for (int i = 0; i < Frames.Count; i++)
        {
            Console.WriteLine($"     {i + 1,2}  {Frames[i].Replace(ProbeType, "StackProbe", StringComparison.Ordinal)}");
        }
    }
}
