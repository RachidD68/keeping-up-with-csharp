using System.Threading.Channels;
using ChatStream.Models;
using ChatStream.Theme10_Capstone;
using Xunit;

namespace ChatStream.Tests;

/// <summary>
/// Failure paths of the Ch11 Pattern 7 listing (MessageBus + RunPipelineAsync).
/// </summary>
public sealed class MessageBusPipelineTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ChatMessage Heartbeat(int i) =>
        ChatMessage.Create("system", $"heartbeat {i}", "ops");

    [Fact(Timeout = 10_000)]
    public async Task Stopping_token_shuts_the_pipeline_down_without_an_exception()
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        stop.CancelAfter(250);

        await MessageBusPipelineDemo.RunPipelineAsync(Heartbeat, stop.Token);
    }

    [Fact(Timeout = 10_000)]
    public async Task Producer_failure_reaches_the_caller_instead_of_hanging()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            MessageBusPipelineDemo.RunPipelineAsync(
                i => i < 2 ? Heartbeat(i) : throw new InvalidOperationException("feed lost"),
                Ct));

        Assert.Equal("feed lost", ex.Message);
    }

    [Fact(Timeout = 10_000)]
    public async Task Completing_with_an_error_ends_every_consumer_with_that_error()
    {
        await using var bus = new MessageBus(capacity: 4);
        await bus.PublishAsync(Heartbeat(0), Ct);

        async Task<int> DrainAsync()
        {
            int n = 0;
            await foreach (var _ in bus.ConsumeAsync(Ct)) n++;
            return n;
        }

        var c1 = DrainAsync();
        var c2 = DrainAsync();
        bus.Complete(new TimeoutException("upstream"));

        await Assert.ThrowsAsync<TimeoutException>(() => c1);
        await Assert.ThrowsAsync<TimeoutException>(() => c2);
    }

    [Fact(Timeout = 10_000)]
    public async Task Dispose_is_idempotent_and_rejects_later_publishes()
    {
        var bus = new MessageBus(capacity: 4);
        await bus.PublishAsync(Heartbeat(0), Ct);

        await bus.DisposeAsync();
        await bus.DisposeAsync();

        await Assert.ThrowsAsync<ChannelClosedException>(
            () => bus.PublishAsync(Heartbeat(1), Ct).AsTask());
    }
}
