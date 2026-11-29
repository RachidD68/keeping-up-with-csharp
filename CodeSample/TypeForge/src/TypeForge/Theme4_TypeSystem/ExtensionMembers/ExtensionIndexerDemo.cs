namespace TypeForge.Theme4_TypeSystem;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//  Feature: Extension Indexers
//  Introduced: C# 15
//  Theme: 4 — Type System & OOP Flexibility
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  PROBLEM
//  -------
//  C# 14 extension blocks added extension properties, but an
//  indexer was still off-limits.  To reach the children of a
//  TypeNode you called a helper method, ChildAt(node, 1),
//  and nested lookups read inside out.
//
//  SOLUTION
//  --------
//  C# 15 lets an extension block declare `this[...]`.  The
//  block needs a NAMED receiver, extension(TypeNode node), so
//  the indexer body can refer to it.  Add an extension Count
//  next to an int indexer and `^1` works too.
//
//  WHY IT MATTERS
//  ──────────────
//  TypeNode is a record hierarchy we would rather not touch.
//  Its children become node[0], node[^1] and node[1, 0]
//  without adding a single member to the model.
//
//  TRY IT
//  ──────
//  1. Add `this[string name]` that finds a tuple element by name.
//  2. Add a Range indexer: node[1..] for "all but the first".
//  3. Delete the extension Count and watch node[^1] stop compiling.
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

/// <summary>
/// Demonstrates C# 15 extension indexers over the TypeNode hierarchy.
/// Completes TRY IT step 3 of <see cref="ShapeExtensionsDemo"/>.
/// </summary>
public static class ExtensionIndexerDemo
{
    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — helper methods only (C# 3–14)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Before: a classic extension method is the closest thing to
    /// an indexer.  Nested calls read inside out.
    /// </summary>
    private static TypeNode ChildAt(this TypeNode node, int index) =>
        node.Children[index];

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — extension indexers (C# 15)
    // ──────────────────────────────────────────────────────────

    /// <summary>
    /// Extension members for <see cref="TypeNode"/>, including indexers.
    /// </summary>
    /// <param name="node">The named receiver; indexers require one.</param>
    extension(TypeNode node)
    {
        /// <summary>The direct child nodes, in declaration order.</summary>
        public IReadOnlyList<TypeNode> Children => node switch
        {
            ArrayType a => [a.ElementType],
            NullableType n => [n.InnerType],
            GenericType g => g.TypeArguments,
            TupleType t => [.. t.Elements.Select(e => e.Type)],
            FunctionType f => [.. f.Parameters, f.ReturnType],
            _ => [],
        };

        /// <summary>Number of children. Also enables node[^1].</summary>
        public int Count => node.Children.Count;

        /// <summary>The child at <paramref name="index"/>.</summary>
        public TypeNode this[int index] => node.Children[index];

        /// <summary>Walks a path of child indexes: node[1, 0].</summary>
        public TypeNode this[params ReadOnlySpan<int> path]
        {
            get
            {
                var current = node;
                foreach (var index in path)
                    current = current.Children[index];
                return current;
            }
        }
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // Indexers were the last everyday member kind missing from
    // extension blocks.  With them, a type you do not own (or do
    // not want to change) can be navigated with the same syntax as
    // an array or a list, so call sites read like data, not like
    // plumbing: type[1, 0] instead of type.ChildAt(1).ChildAt(0).

    // GOING DEEPER:
    // - The receiver must be named.  extension(TypeNode) with no
    //   name is a static-only block, and an indexer is an instance
    //   member, so it has nothing to index into (CS9303).
    // - Implicit Index support works with extensions: an extension
    //   Count plus an extension this[int] is enough for node[^1].
    // - Overloads follow normal rules.  this[int] wins for a single
    //   argument; two or more arguments bind to the params path
    //   indexer.
    // - Extension indexers are lowered to static get_Item methods
    //   on ExtensionIndexerDemo, just like extension properties
    //   become static get_ methods.  No wrapper object is created;
    //   the only allocation here is the Children list this demo
    //   builds on each call.
    // - Read-only here.  A setter is allowed, but TypeNode records
    //   are immutable, so there is nothing to assign.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Add `public TypeNode this[string name]` to the extension
    // block that returns the TupleType element with that name, and
    // throws KeyNotFoundException otherwise.  Then print tuple["Age"].

    public static void Run()
    {
        Console.WriteLine("╔═══ Extension Indexers (C# 15) ═══╗\n");

        var intType = new PrimitiveType("int", 4);
        var stringType = new PrimitiveType("string", -1);
        var boolType = new PrimitiveType("bool", 1);

        // Dictionary<string, int[]?>
        TypeNode dictionary = new GenericType("Dictionary",
        [
            stringType,
            new NullableType(new ArrayType(intType))
        ]);

        // Func<string, int, bool>
        TypeNode function = new FunctionType([stringType, intType], boolType);

        // ── 1. Before: helper methods ────────────────────────
        Console.WriteLine("── Before: Extension Method Helper ──");
        Console.WriteLine($"  dictionary.ChildAt(1).ChildAt(0) → {dictionary.ChildAt(1).ChildAt(0).Format()}");

        // ── 2. Extension indexer ─────────────────────────────
        Console.WriteLine("\n── Extension Indexer: node[i] ──");
        Console.WriteLine($"  {dictionary.Format()} has {dictionary.Count} children");
        for (int i = 0; i < dictionary.Count; i++)
            Console.WriteLine($"    dictionary[{i}] → {dictionary[i].Format()}");

        // ── 3. Index from end ────────────────────────────────
        Console.WriteLine("\n── Index From End: node[^1] ──");
        Console.WriteLine($"  {function.Format()}");
        Console.WriteLine($"    function[0]  → {function[0].Format()}");
        Console.WriteLine($"    function[^1] → {function[^1].Format()}  (return type)");

        // ── 4. Path indexer ──────────────────────────────────
        Console.WriteLine("\n── Path Indexer: node[1, 0, 0] ──");
        Console.WriteLine($"    dictionary[1]       → {dictionary[1].Format()}");
        Console.WriteLine($"    dictionary[1, 0]    → {dictionary[1, 0].Format()}");
        Console.WriteLine($"    dictionary[1, 0, 0] → {dictionary[1, 0, 0].Format()}");

        // ── 5. Out of range ──────────────────────────────────
        Console.WriteLine("\n── Leaf Nodes Have No Children ──");
        try
        {
            _ = intType[0];
        }
        catch (ArgumentOutOfRangeException)
        {
            Console.WriteLine($"  int has {intType.Count} children; int[0] throws ArgumentOutOfRangeException");
        }

        // ── 6. Key insight ───────────────────────────────────
        Console.WriteLine("\n── Key Insight ──");
        Console.WriteLine("  extension(TypeNode node) { public TypeNode this[int i] => ...; }");
        Console.WriteLine("  Indexers complete \"extension everything\": the model stays");
        Console.WriteLine("  untouched, and call sites read like array access.");
    }
}
