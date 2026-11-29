namespace ChatStream.Theme10_Capstone;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//  Capstone: Async Pipeline Pattern — the Ch11 listing
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
//
//  PROBLEM
//  -------
//  A producer/consumer pipeline has three ways to end: the
//  host asks it to stop, the producer fails, or a consumer
//  fails. The naive version handles only the first; when the
//  producer throws, the consumers wait on a channel that will
//  never complete, and Task.WhenAll never returns.
//
//  SOLUTION
//  --------
//  The producer always completes the channel, so consumers
//  can never wait forever. When it fails it passes its
//  exception, so consumers waiting on the channel end with
//  that error rather than finishing as if the feed had simply
//  ended. A consumer that fails cancels a token shared by the
//  whole pipeline, so the producer and the other consumers
//  stop too.
//
//  TRY IT
//  ──────
//  1. Make the producer throw after ten messages and watch
//     the caller receive the producer's exception.
//  2. Remove the finally block's bus.Complete() as well as
//     bus.Complete(ex), and watch the consumers hang.
//  3. ChatStream.Tests/MessageBusPipelineTests.cs pins the
//     producer-failure path down with a timeout.
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

/// <summary>
/// A bounded, multi-reader, multi-writer message bus over a channel.
/// </summary>
public sealed class MessageBus : IAsyncDisposable
{
    private readonly Channel<ChatMessage> _channel;
    private int _disposed;

    public MessageBus(int capacity = 100)
    {
        _channel = Channel.CreateBounded<ChatMessage>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait, // backpressure
                SingleReader = false,
                SingleWriter = false
            });
    }

    public ValueTask PublishAsync(
        ChatMessage message, CancellationToken ct = default)
        => _channel.Writer.WriteAsync(message, ct);

    // No more messages. Pass the producer's exception to fail every consumer.
    public void Complete(Exception? error = null)
        => _channel.Writer.TryComplete(error);

    public IAsyncEnumerable<ChatMessage> ConsumeAsync(
        CancellationToken ct = default)
        => _channel.Reader.ReadAllAsync(ct);

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _channel.Writer.TryComplete();
            while (_channel.Reader.TryRead(out _)) { } // discard what nobody read
        }
        return ValueTask.CompletedTask;
    }
}

/// <summary>
/// The orchestration that Ch11 quotes, plus a runner for the demo menu.
/// </summary>
public static class MessageBusPipelineDemo
{
    public static async Task RunPipelineAsync(
        Func<int, ChatMessage> produce, CancellationToken stoppingToken)
    {
        await using var bus = new MessageBus(capacity: 256);
        using var pipeline =
            CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var ct = pipeline.Token;

        async Task ProduceAsync()
        {
            try
            {
                for (int i = 0; ; i++)
                {
                    await bus.PublishAsync(produce(i), ct);
                    await Task.Delay(100, ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                bus.Complete(ex); // consumers end with this error, not a hang
                throw;
            }
            finally
            {
                bus.Complete();   // no-op if already completed
            }
        }

        async Task ConsumeAsync(int id)
        {
            try
            {
                await foreach (var message in bus.ConsumeAsync(ct))
                    Console.WriteLine($"[consumer {id}] {message.Content}");
            }
            catch
            {
                await pipeline.CancelAsync(); // one failed stage stops the rest
                throw;
            }
        }

        try
        {
            await Task.WhenAll(ProduceAsync(), ConsumeAsync(1), ConsumeAsync(2));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // expected on shutdown; any other failure propagates
        }
    }

    public static async Task RunAsync()
    {
        Console.WriteLine("╔═══ Capstone: Message Bus Pipeline (Ch11 listing) ═══╗\n");

        Console.WriteLine("── Graceful shutdown after 450 ms ──");
        using (var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(450)))
        {
            await RunPipelineAsync(
                i => ChatMessage.Create("system", $"heartbeat {i}", "ops"), stop.Token);
        }
        Console.WriteLine("    Stopped cleanly.");

        Console.WriteLine("\n── Producer failure after three messages ──");
        try
        {
            await RunPipelineAsync(
                i => i < 3
                    ? ChatMessage.Create("system", $"heartbeat {i}", "ops")
                    : throw new InvalidOperationException("Sensor feed went away."),
                CancellationToken.None);
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"    Pipeline faulted, no hang: {ex.Message}");
        }
    }
}
