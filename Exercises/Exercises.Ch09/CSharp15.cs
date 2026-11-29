// Chapter 9 — Asynchronous Programming Evolution — NEW IN .NET 11
// ----------------------------------------------------------------
// Exercise: Write a three-level async chain for a chat history
//   loader (LoadHistoryAsync awaits FetchPageAsync, which awaits
//   ReadPageAsync) whose innermost method returns the live stack as
//   a list of frame names. Run it twice from a file-based app: once
//   as it is, and once with #:property Features=runtime-async=on.
//   Print the frame count on the hot path and after an
//   await Task.Yield(), and have the program say which mode
//   compiled it.
//
// Hint: Under runtime async the compiler marks each async method
//   with MethodImplAttributes.Async instead of generating a state
//   machine, so MethodImplementationFlags tells you the mode.
//   new StackTrace() captures the live stack.
// ----------------------------------------------------------------
//
// This file is self-contained on purpose: the project compiles it
// with classic async, and a file-based app can pull the same source
// in with #:include and compile it with runtime async:
//
//   #!/usr/bin/env dotnet
//   #:include Exercises.Ch09/CSharp15.cs
//   #:property Features=runtime-async=on
//
//   await KeepUpCs.Exercises.Ch09.CSharp15Demo.RunAsync();

using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace KeepUpCs.Exercises.Ch09;

/// <summary>
/// A three-level async chain that captures the live stack at the bottom.
/// </summary>
public static class HistoryLoader
{
    /// <summary>
    /// True when this assembly was compiled with runtime-async=on: the
    /// method then carries <see cref="MethodImplAttributes.Async"/>
    /// instead of a compiler-generated state machine.
    /// </summary>
    public static bool IsRuntimeAsync =>
        typeof(HistoryLoader).GetMethod(nameof(LoadHistoryAsync))!
            .MethodImplementationFlags.HasFlag(MethodImplAttributes.Async);

    /// <summary>Level 1. Awaits level 2.</summary>
    public static async Task<IReadOnlyList<string>> LoadHistoryAsync(bool suspend)
    {
        if (suspend) await Task.Yield();
        return await FetchPageAsync(suspend);
    }

    /// <summary>Level 2. Awaits level 3.</summary>
    private static async Task<IReadOnlyList<string>> FetchPageAsync(bool suspend)
    {
        if (suspend) await Task.Yield();
        return await ReadPageAsync(suspend);
    }

    /// <summary>Level 3. Returns the live stack, innermost frame first.</summary>
    private static async Task<IReadOnlyList<string>> ReadPageAsync(bool suspend)
    {
        if (suspend) await Task.Yield();
        return CaptureLiveStack();
    }

    // NoInlining keeps this frame (which we skip) from being folded into
    // ReadPageAsync, so skipFrames: 1 always lands on the caller.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IReadOnlyList<string> CaptureLiveStack()
    {
        string[] frames =
        [
            .. new StackTrace(skipFrames: 1, fNeedFileInfo: false)
                .GetFrames()
                .Select(f => DiagnosticMethodInfo.Create(f) is { } m
                    ? $"{ShortTypeName(m.DeclaringTypeName)}.{m.Name}"
                    : "<unknown>"),
        ];

        // Cut everything below the outermost LoadHistoryAsync frame (the
        // demo runner, Main), so both modes count the same thing. After a
        // real suspension the entry frame isn't on the stack at all.
        var entry = Array.LastIndexOf(frames, $"{nameof(HistoryLoader)}.{nameof(LoadHistoryAsync)}");
        return entry >= 0 ? frames[..(entry + 1)] : frames;
    }

    private static string ShortTypeName(string fullName) =>
        fullName.StartsWith("KeepUpCs.Exercises.Ch09.", StringComparison.Ordinal)
            ? fullName["KeepUpCs.Exercises.Ch09.".Length..]
            : fullName;
}

public static class CSharp15Demo
{
    public static async Task RunAsync()
    {
        Console.WriteLine("Ch09 New in .NET 11 — live stack, classic vs runtime async");
        Console.WriteLine(new string('─', 60));

        var mode = HistoryLoader.IsRuntimeAsync
            ? "runtime async (runtime-async=on)"
            : "classic async (compiler-generated state machines)";
        Console.WriteLine($"  Compiled as: {mode}");

        Print("Hot path (no suspension)", await HistoryLoader.LoadHistoryAsync(suspend: false));
        Print("After await Task.Yield()", await HistoryLoader.LoadHistoryAsync(suspend: true));
    }

    private static void Print(string scenario, IReadOnlyList<string> frames)
    {
        int moveNext = frames.Count(f => f.Contains(">d__", StringComparison.Ordinal));
        Console.WriteLine();
        Console.WriteLine($"  {scenario}: {frames.Count} frames, {moveNext} MoveNext");
        foreach (var frame in frames)
        {
            Console.WriteLine($"    {frame}");
        }
    }
}
