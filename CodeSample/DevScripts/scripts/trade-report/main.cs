#!/usr/bin/env dotnet
// ╔══════════════════════════════════════════════════════════╗
// ║  Multi-File File-Based App: Trade Report                ║
// ║  Run directly: dotnet run main.cs                       ║
// ║  Requires: .NET 11 SDK or later (#:include)             ║
// ╚══════════════════════════════════════════════════════════╝
//
// A file-based app no longer has to be one file. The #:include
// directive (.NET 11 SDK, and .NET SDK 10.0.300 or later)
// pulls sibling .cs files into the same compilation, so the script
// can keep its types and helpers in their own files while still
// running without a .csproj. This repo targets net11.0, hence the
// .NET 11 SDK requirement above.
//
// Only this entry-point file may contain top-level statements; the
// included files hold types. The #! line on line 1 marks this file
// as the entry point (the SDK raises CA2266 for a multi-file app
// whose entry point lacks it).
//
// To run: dotnet run main.cs
// (from scripts/trade-report/ or with the full path)

#:include models.cs
#:include report-formatter.cs

var today = DateOnly.FromDateTime(DateTime.UtcNow);
var trades = SampleTrades.For(today);

TickerTotal[] summary = [.. trades
    .GroupBy(t => t.Ticker)
    .Select(g => new TickerTotal(g.Key, g.Sum(t => t.Notional), g.Count()))
    .OrderByDescending(x => x.Total)
    .Take(10)];

Console.WriteLine(ReportFormatter.Render(today, summary));
