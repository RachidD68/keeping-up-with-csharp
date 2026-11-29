#!/usr/bin/env dotnet
#:include ../src/ChatStream/Theme8_Async/RuntimeAsync/StackProbe.cs
#:property Features=runtime-async=on

// ╔══════════════════════════════════════════════════════════╗
// ║  Runtime Async comparison, part 2 of 2: RUNTIME async    ║
// ║  Run from ChatStream/scripts:                            ║
// ║    dotnet run async-stack-runtime.cs                     ║
// ║                                                          ║
// ║  Identical to async-stack-classic.cs except for the      ║
// ║  #:property line that turns runtime-async on.            ║
// ╚══════════════════════════════════════════════════════════╝

await ChatStream.Theme8_Async.StackProbe.PrintReportAsync();
