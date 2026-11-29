#!/usr/bin/env dotnet
#:include ../src/ChatStream/Theme8_Async/RuntimeAsync/StackProbe.cs

// ╔══════════════════════════════════════════════════════════╗
// ║  Runtime Async comparison, part 1 of 2: CLASSIC async    ║
// ║  Run from ChatStream/scripts:                            ║
// ║    dotnet run async-stack-classic.cs                     ║
// ║                                                          ║
// ║  Identical to async-stack-runtime.cs except for the one  ║
// ║  #:property line that turns runtime-async on.            ║
// ╚══════════════════════════════════════════════════════════╝

await ChatStream.Theme8_Async.StackProbe.PrintReportAsync();
