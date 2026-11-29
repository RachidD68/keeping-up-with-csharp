// Chapter 2 — Expressiveness & Boilerplate Reduction — NEW IN C# 15
// ----------------------------------------------------------------
// Exercise: A file scanner like the ones in DevScripts should skip
//   build and tooling folders. Build a HashSet<string> of ignored folder names
//   ("bin", "obj", ".vs", "node_modules") that compares names
//   case-insensitively, using a collection expression argument
//   instead of new + Add. Write IsIgnored(string path) that
//   returns true when any folder in the path is in the set, and
//   collect the ignored paths into a List<string> whose capacity
//   is set the same way. Then build the folder set again as an
//   ImmutableHashSet<string> and compare the counts with and
//   without the comparer.
//
// Hint: with(...) must be the first element, and its arguments go
//   wherever new HashSet<string>(...) would have sent them.
// ----------------------------------------------------------------

using System.Collections.Immutable;

namespace KeepUpCs.Exercises.Ch02;

public static class IgnoredFolders
{
    // with(...) forwards the comparer to the HashSet<string> constructor
    private static readonly HashSet<string> Names =
        [with(StringComparer.OrdinalIgnoreCase), "bin", "obj", ".vs", "node_modules"];

    /// <summary>
    /// Returns true when any folder segment of <paramref name="path"/>
    /// is an ignored folder name, whatever its casing.
    /// </summary>
    public static bool IsIgnored(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var segments = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);

        // the last segment is the file name, not a folder
        foreach (var folder in segments[..^1])
        {
            if (Names.Contains(folder))
                return true;
        }

        return false;
    }

    /// <summary>Returns the paths an analyzer should skip.</summary>
    public static List<string> Filter(params ReadOnlySpan<string> paths)
    {
        // capacity is a constructor argument too
        List<string> ignored = [with(capacity: paths.Length)];
        foreach (var path in paths)
        {
            if (IsIgnored(path))
                ignored.Add(path);
        }

        return ignored;
    }
}

public static class CSharp15Demo
{
    public static void Run()
    {
        Console.WriteLine("Ch02 New in C# 15 — Collection expression arguments");
        Console.WriteLine(new string('─', 60));

        var skipped = IgnoredFolders.Filter(
            "src/DevScripts/Program.cs",
            "src/DevScripts/Bin/Debug/DevScripts.dll",
            "src/DevScripts/OBJ/project.assets.json",
            "tools/node_modules/left-pad/index.js",
            "README.md");

        Console.WriteLine($"  skipped {skipped.Count} of 5 paths:");
        foreach (var path in skipped)
            Console.WriteLine($"    {path}");

        // with(...) feeds the CollectionBuilder method (ImmutableHashSet.Create)
        ImmutableHashSet<string> withComparer =
            [with(StringComparer.OrdinalIgnoreCase), "bin", "Bin", "BIN", "obj"];
        ImmutableHashSet<string> withoutComparer = ["bin", "Bin", "BIN", "obj"];

        Console.WriteLine($"  ImmutableHashSet with comparer    → Count={withComparer.Count}");
        Console.WriteLine($"  ImmutableHashSet without comparer → Count={withoutComparer.Count}");
    }
}
