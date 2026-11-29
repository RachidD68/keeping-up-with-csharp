// Chapter 5 — Type System & OOP Flexibility — NEW IN C# 15
// ----------------------------------------------------------------
// Exercise: Model a document outline as a closed record
//   OutlineNode with three sealed cases: Section(string Title,
//   IReadOnlyList<OutlineNode> Children), Paragraph(string Text),
//   and CodeListing(string Language, int Lines). Write
//   WordCount(OutlineNode node), a switch expression with no
//   discard arm, that counts the words in section titles and
//   paragraphs and treats a code listing as zero words. Add a
//   fourth case, Quote(string Text), and read the CS8509 warning
//   before you add its arm. Finally, give OutlineNode an extension
//   block with an extension Count and a this[int] indexer over a
//   section's children, so outline[1][0] and outline[^1] work.
//
// Hint: Only Section has children, so the other cases return an
//   empty list. The indexer needs a named receiver,
//   extension(OutlineNode node), not extension(OutlineNode).
// ----------------------------------------------------------------

namespace KeepUpCs.Exercises.Ch05;

/// <summary>
/// Closed base: implicitly abstract, and its direct subtypes must
/// live in this assembly, so the compiler knows all four cases.
/// </summary>
public closed record OutlineNode;

/// <summary>A titled section that owns child nodes.</summary>
public sealed record Section(string Title, IReadOnlyList<OutlineNode> Children) : OutlineNode;

/// <summary>A paragraph of prose.</summary>
public sealed record Paragraph(string Text) : OutlineNode;

/// <summary>A code listing; it contributes no words.</summary>
public sealed record CodeListing(string Language, int Lines) : OutlineNode;

/// <summary>
/// The fourth case. Before its arm was added to WordCount, the
/// build reported CS8509: the pattern 'Quote' is not covered.
/// </summary>
public sealed record Quote(string Text) : OutlineNode;

/// <summary>Extension members that make an outline indexable.</summary>
public static class OutlineExtensions
{
    // The receiver is named: an indexer is an instance member, so an
    // unnamed extension(OutlineNode) block cannot declare one (CS9303).
    extension(OutlineNode node)
    {
        /// <summary>Direct children; only a Section has any.</summary>
        public IReadOnlyList<OutlineNode> Children => node switch
        {
            Section s => s.Children,
            Paragraph or CodeListing or Quote => [],
        };

        /// <summary>Number of children. Together with this[int], enables node[^1].</summary>
        public int Count => node.Children.Count;

        /// <summary>The child at <paramref name="index"/>.</summary>
        public OutlineNode this[int index] => node.Children[index];
    }
}

public static class Outline
{
    /// <summary>
    /// Exhaustive with no discard arm. Delete the Quote arm and the
    /// build warns CS8509 (an error under TreatWarningsAsErrors).
    /// </summary>
    public static int WordCount(OutlineNode node) => node switch
    {
        Section s => Words(s.Title) + s.Children.Sum(WordCount),
        Paragraph p => Words(p.Text),
        CodeListing => 0,
        Quote q => Words(q.Text),
    };

    private static int Words(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>One-line label for a node, used by the demo output.</summary>
    public static string Label(OutlineNode node) => node switch
    {
        Section s => $"Section \"{s.Title}\" ({s.Count} children)",
        Paragraph p => $"Paragraph \"{p.Text}\"",
        CodeListing c => $"CodeListing {c.Language}, {c.Lines} lines",
        Quote q => $"Quote \"{q.Text}\"",
    };
}

public static class CSharp15Demo
{
    public static void Run()
    {
        Console.WriteLine("Ch05 New in C# 15 — closed hierarchy + extension indexer");
        Console.WriteLine(new string('─', 60));

        OutlineNode outline = new Section("Closed hierarchies",
        [
            new Paragraph("Sealing the leaves does not close the base."),
            new Section("The solution",
            [
                new Paragraph("Mark the base closed."),
                new CodeListing("csharp", 6),
            ]),
            new Quote("The build proves I did."),
        ]);

        Console.WriteLine($"  outline        → {Outline.Label(outline)}");
        Console.WriteLine($"  outline[0]     → {Outline.Label(outline[0])}");
        Console.WriteLine($"  outline[1][0]  → {Outline.Label(outline[1][0])}");
        Console.WriteLine($"  outline[1][^1] → {Outline.Label(outline[1][^1])}");
        Console.WriteLine($"  outline[^1]    → {Outline.Label(outline[^1])}");

        Console.WriteLine();
        Console.WriteLine($"  Word count: {Outline.WordCount(outline)}");

        Console.WriteLine();
        Console.WriteLine("  WordCount has no discard arm: a fifth case would be");
        Console.WriteLine("  reported as CS8509 at build time, not found at run time.");
    }
}
