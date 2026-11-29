# Keeping Up with C# — Second Edition

<p align="center">
  <img src="assets/cover-front.png" alt="Keeping Up with C#, Second Edition — cover" width="420">
</p>

<p align="center"><strong>From C# 5 to C# 15: A Thematic Journey Through Language Evolution</strong></p>

<p align="center"><em>Ninety-three features across nine themes, composed into eight patterns — the vocabulary of modern .NET.</em></p>

<p align="center">
  <strong>📖 <a href="https://leanpub.com/keepingupwithc">Get the book on Leanpub</a></strong>
</p>

<p align="center"><sub>This repository hosts the companion code, errata, and reader feedback for the book. .NET 11 · C# 15.</sub></p>

---

## What's in this book

C# is a different language than it was a decade ago. Records, pattern matching,
nullable reference types, `Span<T>`, source generators, generic math, the
`field` keyword, extension members, and now union types: ninety-three features
have shipped between C# 5 and C# 15, and most developers have caught only a
handful.

This book is the thematic tour. Each of the eleven chapters takes a theme
(expressiveness, data modeling, control flow, the type system, safety, memory,
interop, async, tooling) and walks through the features that compose into the
idioms modern .NET libraries actually use. The final chapter is a capstone of
eight composite patterns you'll recognise from Kestrel, ASP.NET Core and the
BCL, ending with Exhaustive Domain Modeling, where the compiler proves every
case is handled.

## What's new in the Second Edition

- **C# 15 across seven chapters:** union types, exhaustive switches over unions,
  labeled `break`/`continue`, closed hierarchies, extension indexers, static
  interface members on older runtimes, collection expression arguments,
  `#:include` for file-based apps, and a first look at the memory-safety preview.
- **.NET 11 where it changes your code:** runtime-native async (with measured
  stack traces), LINQ `FullJoin`, JSON Lines + Zstandard archiving.
- **Pattern 8, Exhaustive Domain Modeling,** in the capstone chapter.
- **First-edition claims corrected,** and the samples the book calls production
  patterns now ship with **failure-path tests**.
- **Six new C# 15 exercises,** for 28 worked solutions.

## Table of Contents

| #    | Chapter                                          | Features (selected)                                                    |
|------|--------------------------------------------------|------------------------------------------------------------------------|
| 1    | The Foundation (C# 1–4)                          | Generics, LINQ, lambdas, `yield return`, extension methods, `FullJoin` (.NET 11) |
| 2    | Expressiveness & Boilerplate Reduction           | String interpolation, primary constructors, collection expressions with `with(...)`, the `field` keyword, file-based apps |
| 3    | Data Modeling & Functional Techniques            | `record class` / `record struct`, init-only, with-expressions, required members, **union types (C# 15)** |
| 4    | Evolution of Control Flow                        | Pattern matching, switch expressions, list patterns, exhaustiveness over unions, **labeled break/continue (C# 15)** |
| 5    | Type System & OOP Flexibility                    | Static abstract members, generic math, extension members, **closed hierarchies and extension indexers (C# 15)** |
| 6    | Safety & Robustness                              | Nullable reference types, `CallerArgumentExpression`, `System.Threading.Lock` |
| 7    | Memory & Allocation Control (deep-dive)          | `Span<T>`, `stackalloc`, ref structs, `ArrayPool<T>`, UTF-8 string literals |
| 8    | Low-Level & Interop Primitives                   | `nint` / `nuint`, function pointers, `[LibraryImport]`, memory-safety preview |
| 9    | Asynchronous Programming Evolution (deep-dive)   | The state machine, **runtime-native async (.NET 11)**, `ValueTask<T>`, async streams |
| 10   | Compiler & Tooling Integration                   | Source generators (`IIncrementalGenerator`), interceptors, partial members |
| 11   | Modern C# in Practice — Capstone (8 Patterns)    | Eight composite patterns combining features from all earlier themes    |
| A    | Migration & Adoption Guide                       | `LangVersion` vs. `TargetFramework`, NRT rollout, `.editorconfig`, adoption priority matrix |
| B    | Feature Quick-Reference Index                    | All features alphabetised with version, theme, project, and pattern    |
| C    | Exercise Solutions                               | The 28 worked answers, mirrored in [`Exercises/`](./Exercises)         |

## Who this book is for

> · *…have written C# for years and feel the language moved on without them*
> · *…came from Java, Go, TypeScript, or Rust and want the modern idioms*
> · *…lead a team deciding which features to adopt in a legacy codebase*

Every chapter assumes you can read C# 5 fluently. It does not assume you've
used anything past C# 7.

## Inside the companion code

Each project under [`CodeSample/`](./CodeSample) is self-contained: clone the
repo and `dotnet run` any project. Pick the project the chapter you're reading
is anchored in.

| Project                                     | Themes         | What it demonstrates                                              |
|---------------------------------------------|----------------|-------------------------------------------------------------------|
| [QuantLite](./CodeSample/QuantLite)         | 0, 2, 3, 10    | Financial trade modeller: records, pattern matching, union types, Immutable Data and Exhaustive Domain Modeling Patterns |
| [DevScripts](./CodeSample/DevScripts)       | 1, 9, 10       | Developer toolbox: expressiveness features, file-based scripts, a real `IIncrementalGenerator` |
| [ChatStream](./CodeSample/ChatStream)       | 5, 8, 10       | Real-time messaging: NRT, `Channel<T>` pipelines, runtime-native async, Null-Safe and Async Pipeline Patterns |
| [TypeForge](./CodeSample/TypeForge)         | 4, 10          | Type-system playground: generic math, closed hierarchies, extension indexers, Generic Math Pattern |
| [PerfBench](./CodeSample/PerfBench)         | 6, 7, 10       | Benchmarking harness: `Span<T>`, `stackalloc`, pooled buffers, BenchmarkDotNet, Zero-Allocation Pattern |

Every project targets **net11.0** with **C# 15** (set once in
[`Directory.Build.props`](./Directory.Build.props)) and builds with zero
warnings.

### Failure-path tests

The samples that the book presents as production patterns come with tests for
the unhappy path: a pipeline stage that fails, a pooled buffer with stale
contents, a degenerate shape. Each test was checked against the first-edition
code to make sure it would have caught the bug.

```bash
dotnet test CodeSample/ChatStream/ChatStream.sln   # async pipeline: producer and stage failures
dotnet test CodeSample/TypeForge/TypeForge.sln     # shape extensions: NaN, infinity, zero height
dotnet test CodeSample/PerfBench/PerfBench.sln     # pooled buffers: stale memory, empty input
```

## Exercise solutions

The [`Exercises/`](./Exercises) folder is a separate solution with the full
answers to every Practice Exercise in the book: Basic and Intermediate for each
of the 11 chapters, plus a C# 15 exercise for chapters 2, 3, 4, 5, 9 and 11.
One project per chapter, each runnable on its own:

```bash
cd Exercises
dotnet build KeepUpCs.Exercises.sln
dotnet run --project Exercises.Ch03
```

Each answer is also walked through in **Appendix C — Exercise Solutions**.

## Sample snippet (front-cover code card)

The snippet on the front cover comes from QuantLite's
[`TradeResultUnion.cs`](./CodeSample/QuantLite/src/QuantLite/Theme2_DataModeling/UnionTypes/TradeResultUnion.cs):
a C# 15 union with exactly three cases, and a switch the compiler checks for
exhaustiveness.

```csharp
public sealed record TradeExecuted(Guid OrderId, decimal FillPrice);
public sealed record MarginRejected(decimal Shortfall);
public sealed record MarketClosed(DateTimeOffset NextOpen);

// C# 15: one type, exactly three cases
public union TradeResult(TradeExecuted, MarginRejected, MarketClosed);

static string Describe(TradeResult result) => result switch
{
    TradeExecuted t  => $"Filled at {t.FillPrice:N2}",
    MarginRejected m => $"Short {m.Shortfall:N2} of margin",
    MarketClosed c   => $"Closed until {c.NextOpen:t}",
    null             => "Never assigned",
};  // exhaustive: no default arm needed
```

## Platform & Prerequisites

The book targets **.NET 11** and **C# 15**, both released on 10 November 2026.
.NET 11 is a Standard Term Support release; it and .NET 10 LTS are both
supported until November 2028. Appendix A covers staying on .NET 10.

You need:

1. The **.NET 11 SDK** (11.0.100 or later) from [dot.net](https://dot.net).
2. A code editor: Visual Studio 2026, JetBrains Rider, VS Code with the C# Dev
   Kit, or `dotnet run` from any terminal.

## First Edition

The First Edition (C# 5 to C# 14, .NET 10) companion code is preserved under the
tag [`v1.1.0-csharp-14`](https://github.com/RachidD68/keeping-up-with-csharp/tree/v1.1.0-csharp-14).
This edition's code is on `main` and under the tag [`v2.0.0-csharp-15`](https://github.com/RachidD68/keeping-up-with-csharp/tree/v2.0.0-csharp-15).

## Errata & feedback

Found a typo, an outdated API, a code sample that doesn't compile, or a
factual mistake? Help make the next printing better:

- 📋 [**Open an errata report**](https://github.com/RachidD68/keeping-up-with-csharp/issues/new?template=errata.yml) — guided form that asks for the page number, chapter, and what's wrong.
- 🔍 [**Browse known errata**](https://github.com/RachidD68/keeping-up-with-csharp/issues?q=is%3Aissue+label%3Aerrata) — see what's already been reported before filing a duplicate.

For general feedback, questions about the companion code, or suggestions, use
[the Issues tab](https://github.com/RachidD68/keeping-up-with-csharp/issues)
without the `errata` label.

## License

- The **companion code** in this repository is released under the
  [MIT License](./LICENSE) — use it, fork it, build on it freely.
- The **book** itself (Second Edition) is available on
  [Leanpub](https://leanpub.com/keepingupwithc); the full copyright page is
  inside the book.

---

<p align="center"><sub>Built with .NET 11 · C# 15 · Second Edition, November 2026</sub></p>
