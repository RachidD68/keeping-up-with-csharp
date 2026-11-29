using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace ChatStream.Theme10_Capstone;

// ╔══════════════════════════════════════════════════════════╗
// ║  Feature: JSON Lines + Zstandard archive stage           ║
// ║  Introduced: .NET 11 (SerializeAsyncEnumerable with      ║
// ║              topLevelValues, ZstandardStream)            ║
// ║  Theme: 10 — Capstone (extends the Async Pipeline)       ║
// ╚══════════════════════════════════════════════════════════╝

/// <summary>
/// Capstone: the "archive" delivery target of the Async Pipeline,
/// built for real. An <see cref="IAsyncEnumerable{T}"/> of
/// <see cref="ChatMessage"/> streams straight into a Zstandard-compressed
/// JSON Lines file (one message per line) and streams back out again,
/// without ever holding the whole conversation in memory.
/// </summary>
public static class JsonLinesArchivePatternDemo
{
    private const int MessageCount = 1_000;

    private static readonly JsonSerializerOptions JsonOptions = JsonSerializerOptions.Web;

    // ── Message source (same shape as the pipeline's generator) ─

    /// <summary>
    /// A deterministic stream of chat messages. Seeded ids and fixed
    /// timestamps keep the sizes printed below identical on every run.
    /// </summary>
    private static async IAsyncEnumerable<ChatMessage> GenerateMessagesAsync(
        int count,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        string[] senders = ["Alice", "Bob", "Charlie", "Diana"];
        string[] channels = ["general", "dev", "random"];
        var rng = new Random(2026);
        var start = new DateTimeOffset(2026, 11, 10, 9, 0, 0, TimeSpan.Zero);
        var idBytes = new byte[16];

        for (int i = 0; i < count; i++)
        {
            if (i % 100 == 0)
                await Task.Yield(); // a real async source, not a disguised array

            ct.ThrowIfCancellationRequested();
            rng.NextBytes(idBytes);

            yield return new ChatMessage(
                Id: new Guid(idBytes),
                Sender: senders[i % senders.Length],
                Content: $"Pipeline message #{i + 1}",
                Channel: channels[i % channels.Length],
                Timestamp: start.AddSeconds(i * 7));
        }
    }

    // ──────────────────────────────────────────────────────────
    // STEP 1: THE PROBLEM — One giant JSON array (before .NET 11)
    // ──────────────────────────────────────────────────────────

    private static async Task ShowArrayProblemAsync()
    {
        Console.WriteLine("  BEFORE (SerializeAsync of an IAsyncEnumerable → one JSON array):");
        Console.WriteLine();

        using var buffer = new MemoryStream();
        await JsonSerializer.SerializeAsync(buffer, GenerateMessagesAsync(3), JsonOptions);

        var text = Encoding.UTF8.GetString(buffer.ToArray());
        Console.WriteLine($"    Lines written : {text.Split('\n').Length}");
        Console.WriteLine($"    Starts with   : {text[..40]}…");
        Console.WriteLine("    ⚠ One document: no appending, no tail -f, no line-level recovery");
        Console.WriteLine("    ⚠ Hand-rolled JSON Lines meant a Serialize + WriteByte('\\n') loop");
        Console.WriteLine();
    }

    // ──────────────────────────────────────────────────────────
    // STEP 2: THE SOLUTION — JSON Lines into Zstandard (.NET 11)
    // ──────────────────────────────────────────────────────────

    /// <summary>Writes the stream as Zstandard-compressed JSON Lines.</summary>
    private static async Task WriteArchiveAsync(
        Stream destination,
        IAsyncEnumerable<ChatMessage> messages,
        CancellationToken ct = default)
    {
        await using var zstd = new ZstandardStream(destination, CompressionLevel.Optimal, leaveOpen: true);

        // topLevelValues: true → one JSON value per line, no enclosing [ ]
        await JsonSerializer.SerializeAsyncEnumerable(
            zstd, messages, topLevelValues: true, JsonOptions, ct);
    }

    /// <summary>Streams the archive back, one message per line.</summary>
    private static async IAsyncEnumerable<ChatMessage> ReadArchiveAsync(
        Stream source,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var zstd = new ZstandardStream(source, CompressionMode.Decompress, leaveOpen: true);

        await foreach (var message in JsonSerializer.DeserializeAsyncEnumerable<ChatMessage>(
            zstd, topLevelValues: true, JsonOptions, ct))
        {
            if (message is not null) // a "null" line deserializes to null
                yield return message;
        }
    }

    /// <summary>Plain line-by-line view of the same archive.</summary>
    private static async Task<(int Lines, long RawBytes, string? FirstLine)> ScanLinesAsync(Stream source)
    {
        await using var zstd = new ZstandardStream(source, CompressionMode.Decompress, leaveOpen: true);
        using var reader = new StreamReader(zstd, Encoding.UTF8);

        int lines = 0;
        long rawBytes = 0;
        string? firstLine = null;

        while (await reader.ReadLineAsync() is { } line)
        {
            firstLine ??= line;
            lines++;
            rawBytes += Encoding.UTF8.GetByteCount(line) + 1; // + '\n'
        }

        return (lines, rawBytes, firstLine);
    }

    private static async Task ShowArchiveRoundTripAsync()
    {
        Console.WriteLine($"  AFTER (JSON Lines + Zstandard, {MessageCount:N0} messages):");
        Console.WriteLine();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var archive = new MemoryStream();

        // ── Write: IAsyncEnumerable → JSON Lines → Zstandard ──
        await WriteArchiveAsync(archive, GenerateMessagesAsync(MessageCount, cts.Token), cts.Token);
        long compressedBytes = archive.Length;

        // ── Read 1: line by line, as any JSONL tool would ─────
        archive.Position = 0;
        var (lines, rawBytes, firstLine) = await ScanLinesAsync(archive);

        // ── Read 2: typed, streaming, one message at a time ───
        archive.Position = 0;
        var perChannel = new Dictionary<string, int>();
        int read = 0;
        int matches = 0;

        await using var expected = GenerateMessagesAsync(MessageCount, cts.Token)
            .GetAsyncEnumerator(cts.Token);

        await foreach (var message in ReadArchiveAsync(archive, cts.Token))
        {
            read++;
            perChannel[message.Channel] = perChannel.GetValueOrDefault(message.Channel) + 1;

            if (await expected.MoveNextAsync() && expected.Current == message)
                matches++;
        }

        Console.WriteLine($"    Lines in archive     : {lines:N0}");
        Console.WriteLine($"    Messages read back   : {read:N0} ({matches:N0} identical to the source)");
        Console.WriteLine($"    Raw JSON Lines       : {rawBytes,9:N0} bytes");
        Console.WriteLine($"    Zstandard compressed : {compressedBytes,9:N0} bytes " +
                          $"({(double)rawBytes / compressedBytes:F1}x smaller)");
        Console.WriteLine($"    Per channel          : " +
                          string.Join(", ", perChannel.Select(kv => $"#{kv.Key} {kv.Value}")));
        Console.WriteLine($"    First line           : {firstLine}");
        Console.WriteLine();
        Console.WriteLine("    ✓ SerializeAsyncEnumerable pulls one message at a time");
        Console.WriteLine("    ✓ topLevelValues: true writes JSON Lines, not an array");
        Console.WriteLine("    ✓ ZstandardStream is in the box — no NuGet package");
        Console.WriteLine("    ✓ Records round-trip by value (record equality)");
    }

    // ──────────────────────────────────────────────────────────
    // STEP 3: WHY IT MATTERS / GOING DEEPER
    // ──────────────────────────────────────────────────────────

    // WHY THIS MATTERS:
    // The pipeline's "archive" target is where chat history goes to live.
    // A JSON array has to be complete to be valid, so a crash mid-write
    // loses the file and appending means rewriting it. JSON Lines is valid
    // after every newline: append, tail, split, and grep all just work.
    // Zstandard shrinks that repetitive text (2.6x here, even with a
    // random GUID on every line), and since .NET 11 it ships in
    // System.IO.Compression next to GZip and Brotli.

    // GOING DEEPER:
    // • topLevelValues is a METHOD parameter, not a JsonSerializerOptions
    //   property. The read side has had it since .NET 9; .NET 11 adds the
    //   write side with SerializeAsyncEnumerable.
    // • Neither side buffers the sequence: memory stays flat whether the
    //   archive holds a thousand messages or a hundred million.
    // • leaveOpen: true lets the caller own the MemoryStream or FileStream;
    //   disposing the ZstandardStream flushes the final Zstandard frame.
    // • DeserializeAsyncEnumerable yields ChatMessage? because a line may
    //   be the literal null. The nullable filter keeps callers clean.
    // • For trimming or Native AOT, pass a JsonTypeInfo<ChatMessage> from a
    //   source-generated JsonSerializerContext instead of JsonOptions.

    // ──────────────────────────────────────────────────────────
    // STEP 4: TRY IT — Hands-on exercise
    // ──────────────────────────────────────────────────────────

    // TODO: Swap the MemoryStream for a FileStream on
    // Path.Combine(Path.GetTempPath(), "chat.jsonl.zst"), then plug
    // WriteArchiveAsync into AsyncPipelinePatternDemo as the real
    // "archive" delivery target. Compare the file size with
    // CompressionLevel.Fastest and CompressionLevel.SmallestSize.

    /// <summary>Runs the complete JSON Lines + Zstandard demonstration.</summary>
    public static async Task RunAsync()
    {
        Console.WriteLine("╔═══ Theme 10 Capstone: JSON Lines + Zstandard Archive ═══╗\n");

        await ShowArrayProblemAsync();
        await ShowArchiveRoundTripAsync();
    }
}
