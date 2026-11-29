using System.Collections.Immutable;

namespace ChatStream.Theme10_Capstone;

// ╔══════════════════════════════════════════════════════════════════╗
// ║  Theme 10 Capstone — Async Pipeline Pattern                      ║
// ║                                                                  ║
// ║  Combines every async feature from Theme 8 into a cohesive       ║
// ║  message-processing pipeline:                                    ║
// ║                                                                  ║
// ║  • async/await for composable async steps                        ║
// ║  • ValueTask for allocation-free fast paths                      ║
// ║  • IAsyncEnumerable for streaming between stages                 ║
// ║  • IAsyncDisposable for resource cleanup                         ║
// ║  • Channels for backpressure between pipeline stages             ║
// ║  • CancellationToken for graceful shutdown                       ║
// ║  • Task combinators for parallel fan-out                         ║
// ║                                                                  ║
// ║  The result: a reference pipeline that ingests, validates,       ║
// ║  transforms, and delivers chat messages with backpressure,       ║
// ║  cancellation, cleanup, and failure propagation: a stage that    ║
// ║  fails stops the others instead of leaving them waiting.         ║
// ║                                                                  ║
// ║  Before production you would add retries with backoff, a         ║
// ║  dead-letter queue for poison messages, and metrics.             ║
// ║  ChatStream.Tests covers the failure paths.                      ║
// ╚══════════════════════════════════════════════════════════════════╝

/// <summary>
/// Capstone: A multi-stage async message processing pipeline.
/// Each stage is connected by channels, streams data with
/// IAsyncEnumerable, and supports graceful shutdown.
/// </summary>
public static class AsyncPipelinePatternDemo
{
    // ── Pipeline stage results ───────────────────────────────

    /// <summary>
    /// A processed message with metadata. AppliedTransforms is an
    /// ImmutableArray, so messages can share one list safely: nobody
    /// can change it under another message's feet.
    /// </summary>
    internal sealed record ProcessedMessage(
        ChatMessage Original,
        string TransformedContent,
        DateTimeOffset ProcessedAt,
        ImmutableArray<string> AppliedTransforms);

    /// <summary>Delivery receipt for a processed message.</summary>
    internal sealed record DeliveryReceipt(
        Guid MessageId,
        string Channel,
        bool Delivered,
        TimeSpan Latency);

    // ── Pipeline stages ──────────────────────────────────────

    /// <summary>
    /// Stage 1: Message Ingestion — produces messages into a channel.
    /// Demonstrates: Channels (bounded, backpressure), async producer.
    /// </summary>
    internal sealed class IngestionStage : IAsyncDisposable
    {
        private readonly Channel<ChatMessage> _output;
        private int _ingested;

        public IngestionStage(int capacity = 10)
        {
            _output = Channel.CreateBounded<ChatMessage>(
                new BoundedChannelOptions(capacity)
                {
                    FullMode = BoundedChannelFullMode.Wait
                });
        }

        public ChannelReader<ChatMessage> Output => _output.Reader;

        /// <summary>
        /// Ingests messages from an async stream into the channel.
        /// The writer is completed on every exit path. On success the
        /// readers drain and finish; on failure they receive the
        /// producer's exception instead of waiting forever.
        /// </summary>
        public async Task IngestAsync(
            IAsyncEnumerable<ChatMessage> source,
            CancellationToken ct = default)
        {
            Exception? failure = null;
            try
            {
                await foreach (var message in source.WithCancellation(ct))
                {
                    await _output.Writer.WriteAsync(message, ct);
                    Interlocked.Increment(ref _ingested);
                }
            }
            catch (Exception ex)
            {
                failure = ex;
                throw;
            }
            finally
            {
                _output.Writer.TryComplete(failure);
            }
        }

        public int IngestedCount => Volatile.Read(ref _ingested);

        public ValueTask DisposeAsync()
        {
            _output.Writer.TryComplete();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// Stage 2: Validation — filters invalid messages.
    /// Demonstrates: ValueTask (fast-path for valid messages),
    /// IAsyncEnumerable composition.
    /// </summary>
    internal static class ValidationStage
    {
        /// <summary>Validates a single message — returns null if invalid.</summary>
        private static ValueTask<ChatMessage?> ValidateAsync(ChatMessage message)
        {
            // Fast synchronous path — no allocation for valid messages
            if (!string.IsNullOrWhiteSpace(message.Content) &&
                !string.IsNullOrWhiteSpace(message.Sender))
            {
                return ValueTask.FromResult<ChatMessage?>(message);
            }

            // Invalid — return null synchronously
            return ValueTask.FromResult<ChatMessage?>(null);
        }

        /// <summary>Filters a stream, yielding only valid messages.</summary>
        public static async IAsyncEnumerable<ChatMessage> FilterAsync(
            ChannelReader<ChatMessage> input,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await foreach (var message in input.ReadAllAsync(ct))
            {
                var validated = await ValidateAsync(message);
                if (validated is not null)
                {
                    yield return validated;
                }
            }
        }
    }

    /// <summary>
    /// Stage 3: Transformation — enriches messages.
    /// Demonstrates: async/await composition, pure transformations.
    /// </summary>
    internal static class TransformationStage
    {
        internal static readonly ImmutableArray<string> Transforms =
            ["sanitize", "format", "enrich"];

        public static async IAsyncEnumerable<ProcessedMessage> TransformAsync(
            IAsyncEnumerable<ChatMessage> input,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await foreach (var message in input.WithCancellation(ct))
            {
                // Simulate async transformation work
                await Task.Delay(20, ct);

                var transformed = new ProcessedMessage(
                    Original: message,
                    TransformedContent: $"[processed] {message.Content}",
                    ProcessedAt: DateTimeOffset.UtcNow,
                    AppliedTransforms: Transforms);

                yield return transformed;
            }
        }
    }

    /// <summary>
    /// Stage 4: Delivery — fan-out to multiple targets.
    /// Demonstrates: Task combinators (WhenAll for parallel delivery).
    /// </summary>
    internal static class DeliveryStage
    {
        /// <summary>A target name that simulates a delivery endpoint that is down.</summary>
        internal const string OfflineTarget = "offline";

        /// <summary>Delivers to a single target channel.</summary>
        private static async Task<DeliveryReceipt> DeliverToChannelAsync(
            ProcessedMessage message,
            string targetChannel,
            CancellationToken ct = default)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            await Task.Delay(15, ct); // Simulate network

            if (targetChannel == OfflineTarget)
            {
                throw new IOException(
                    $"Delivery target '{targetChannel}' is unreachable.");
            }

            sw.Stop();

            return new DeliveryReceipt(
                message.Original.Id,
                targetChannel,
                Delivered: true,
                Latency: sw.Elapsed);
        }

        /// <summary>
        /// Fan-out: delivers to all subscriber channels in parallel.
        /// </summary>
        public static async Task<DeliveryReceipt[]> DeliverAsync(
            ProcessedMessage message,
            string[] targetChannels,
            CancellationToken ct = default)
        {
            var tasks = targetChannels
                .Select(ch => DeliverToChannelAsync(message, ch, ct))
                .ToArray();

            return await Task.WhenAll(tasks);
        }
    }

    /// <summary>
    /// The complete pipeline — connects all stages with channels
    /// and supports graceful shutdown via CancellationToken.
    /// </summary>
    internal sealed class MessagePipeline : IAsyncDisposable
    {
        private readonly IngestionStage _ingestion;
        private readonly List<DeliveryReceipt> _receipts = [];
        private readonly Lock _receiptsLock = new();

        public MessagePipeline(int bufferCapacity = 10)
        {
            _ingestion = new IngestionStage(bufferCapacity);
        }

        public int IngestedCount => _ingestion.IngestedCount;

        /// <summary>
        /// Runs the complete pipeline end-to-end. Ingestion and processing
        /// share one linked token: if either fails, the other is cancelled,
        /// and the original exception (not the cancellation it caused) is
        /// what the caller sees.
        /// </summary>
        public async Task RunAsync(
            IAsyncEnumerable<ChatMessage> source,
            string[] deliveryTargets,
            CancellationToken ct = default)
        {
            Console.WriteLine("    Pipeline starting...\n");

            using var run = CancellationTokenSource.CreateLinkedTokenSource(ct);

            // Stage 1: Ingest, and Stages 2→3→4: Validate → Transform → Deliver
            var ingestTask = CancelOthersOnFailureAsync(
                _ingestion.IngestAsync(source, run.Token), run);
            var processTask = CancelOthersOnFailureAsync(
                ProcessAllAsync(deliveryTargets, run.Token), run);

            // A faulted task outranks a cancelled one, so WhenAll rethrows
            // the real failure. With no failure, both finish normally.
            await Task.WhenAll(ingestTask, processTask);

            Console.WriteLine($"\n    Pipeline complete!");
            Console.WriteLine($"    Ingested: {_ingestion.IngestedCount}");
            Console.WriteLine($"    Delivered: {Receipts.Count} receipts");
        }

        private static async Task CancelOthersOnFailureAsync(
            Task stage, CancellationTokenSource run)
        {
            try
            {
                await stage;
            }
            catch
            {
                await run.CancelAsync();
                throw;
            }
        }

        private async Task ProcessAllAsync(
            string[] targets, CancellationToken ct)
        {
            // Stage 2: Validate
            var validated = ValidationStage.FilterAsync(_ingestion.Output, ct);

            // Stage 3: Transform
            var transformed = TransformationStage.TransformAsync(validated, ct);

            // Stage 4: Deliver each transformed message
            await foreach (var processed in transformed.WithCancellation(ct))
            {
                var receipts = await DeliveryStage.DeliverAsync(
                    processed, targets, ct);

                lock (_receiptsLock)
                {
                    _receipts.AddRange(receipts);
                }

                var avgLatency = receipts.Average(r => r.Latency.TotalMilliseconds);
                Console.WriteLine(
                    $"    ✓ {processed.Original.Sender}: " +
                    $"\"{processed.TransformedContent}\" → " +
                    $"{receipts.Length} targets ({avgLatency:F1}ms avg)");
            }
        }

        public IReadOnlyList<DeliveryReceipt> Receipts
        {
            get { lock (_receiptsLock) return [.. _receipts]; }
        }

        public async ValueTask DisposeAsync()
        {
            await _ingestion.DisposeAsync();
        }
    }

    // ── Message generator (IAsyncEnumerable source) ──────────

    /// <summary>
    /// Generates a stream of test messages for the pipeline.
    /// When <paramref name="failAfter"/> is set, the source throws after
    /// yielding that many messages, the way a dropped upstream
    /// connection would.
    /// </summary>
    internal static async IAsyncEnumerable<ChatMessage> GenerateMessagesAsync(
        int count,
        int? failAfter = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var senders = new[] { "Alice", "Bob", "Charlie", "Diana" };
        var channels = new[] { "general", "dev", "random" };

        for (int i = 0; i < count; i++)
        {
            if (i == failAfter)
            {
                throw new IOException("Upstream connection dropped.");
            }

            await Task.Delay(30, ct);

            var sender = senders[i % senders.Length];
            var channel = channels[i % channels.Length];

            // Occasionally produce an invalid message to test validation
            var content = (i % 7 == 0) ? "" : $"Pipeline message #{i + 1}";

            yield return ChatMessage.Create(sender, content, channel);
        }
    }

    public static async Task RunAsync()
    {
        Console.WriteLine("╔═══ Theme 10 Capstone: Async Pipeline Pattern ═══╗\n");

        // ── 1. Run the full pipeline ─────────────────────────
        Console.WriteLine("── Full Pipeline Run ──");

        var deliveryTargets = new[] { "websocket", "push", "archive" };

        await using var pipeline = new MessagePipeline(bufferCapacity: 5);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var source = GenerateMessagesAsync(10, ct: cts.Token);

        await pipeline.RunAsync(source, deliveryTargets, cts.Token);

        // ── 2. Analyze receipts ──────────────────────────────
        Console.WriteLine("\n── Delivery Analysis ──");
        var receipts = pipeline.Receipts;

        var byChannel = receipts
            .GroupBy(r => r.Channel)
            .Select(g => new
            {
                Channel = g.Key,
                Count = g.Count(),
                AvgLatency = g.Average(r => r.Latency.TotalMilliseconds)
            });

        foreach (var group in byChannel)
        {
            Console.WriteLine(
                $"  {group.Channel}: {group.Count} deliveries " +
                $"(avg {group.AvgLatency:F1}ms)");
        }

        // ── 3. Pipeline with cancellation ────────────────────
        Console.WriteLine("\n── Pipeline with Cancellation ──");
        await using var pipeline2 = new MessagePipeline(bufferCapacity: 3);
        using var shortCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        try
        {
            var longSource = GenerateMessagesAsync(100, ct: shortCts.Token);
            await pipeline2.RunAsync(longSource, ["websocket"], shortCts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("    Pipeline cancelled gracefully!");
            Console.WriteLine($"    Delivered {pipeline2.Receipts.Count} receipts before cancel.");
        }

        // ── 4. Failure paths ─────────────────────────────────
        Console.WriteLine("\n── Failure: the source dies mid-stream ──");
        await using var pipeline3 = new MessagePipeline(bufferCapacity: 3);
        try
        {
            var failing = GenerateMessagesAsync(10, failAfter: 4);
            await pipeline3.RunAsync(failing, ["websocket"]);
        }
        catch (IOException ex)
        {
            Console.WriteLine($"    Pipeline faulted: {ex.Message}");
            Console.WriteLine($"    Ingested {pipeline3.IngestedCount}, " +
                              $"delivered {pipeline3.Receipts.Count}; processing stopped.");
        }

        Console.WriteLine("\n── Failure: a delivery target is down ──");
        await using var pipeline4 = new MessagePipeline(bufferCapacity: 3);
        try
        {
            var steady = GenerateMessagesAsync(100);
            await pipeline4.RunAsync(steady, ["websocket", DeliveryStage.OfflineTarget]);
        }
        catch (IOException ex)
        {
            Console.WriteLine($"    Pipeline faulted: {ex.Message}");
            Console.WriteLine($"    Ingestion was cancelled after {pipeline4.IngestedCount} of 100 messages.");
        }

        // ── 5. Architecture summary ─────────────────────────
        Console.WriteLine("\n── Pipeline Architecture ──");
        Console.WriteLine("  ┌──────────┐    ┌───────────┐    ┌───────────┐    ┌──────────┐");
        Console.WriteLine("  │ Ingest   │ →  │ Validate  │ →  │ Transform │ →  │ Deliver  │");
        Console.WriteLine("  │ (Channel)│    │(ValueTask)│    │(IAsyncEnum)│    │(WhenAll) │");
        Console.WriteLine("  └──────────┘    └───────────┘    └───────────┘    └──────────┘");
        Console.WriteLine("       ↑                                                 ↓");
        Console.WriteLine("  IAsyncEnumerable                              DeliveryReceipt[]");
        Console.WriteLine();

        // ── 6. Features integrated ──────────────────────────
        Console.WriteLine("── C# Features Combined ──");
        Console.WriteLine("  ✓ async/await — composable async stages");
        Console.WriteLine("  ✓ ValueTask — zero-alloc validation fast path");
        Console.WriteLine("  ✓ IAsyncEnumerable — streaming between stages");
        Console.WriteLine("  ✓ IAsyncDisposable — pipeline resource cleanup");
        Console.WriteLine("  ✓ Channels — bounded backpressure buffering");
        Console.WriteLine("  ✓ TryComplete(exception) — a failed producer reaches every reader");
        Console.WriteLine("  ✓ CancellationToken — graceful shutdown, and failure stops all stages");
        Console.WriteLine("  ✓ Task.WhenAll — parallel fan-out delivery");
        Console.WriteLine("  ✓ System.Threading.Lock — thread-safe receipts");
        Console.WriteLine("  ✓ ImmutableArray — transform list shared safely between messages");
    }
}
