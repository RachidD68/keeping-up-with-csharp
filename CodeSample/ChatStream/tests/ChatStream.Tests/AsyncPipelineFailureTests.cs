using System.Threading.Channels;
using System.Collections.Immutable;
using ChatStream.Models;
using ChatStream.Theme10_Capstone;
using Xunit;
using static ChatStream.Theme10_Capstone.AsyncPipelinePatternDemo;

namespace ChatStream.Tests;

/// <summary>
/// Failure paths of the Theme 10 Async Pipeline capstone. Each test has a
/// timeout: the bug these guard against is a pipeline that hangs.
/// </summary>
public sealed class AsyncPipelineFailureTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact(Timeout = 10_000)]
    public async Task Completes_and_delivers_every_valid_message()
    {
        await using var pipeline = new MessagePipeline(bufferCapacity: 2);

        await pipeline.RunAsync(GenerateMessagesAsync(8, ct: Ct), ["a", "b"], Ct);

        // Every seventh message (i == 0 and i == 7) has empty content and is
        // filtered out; the other six each go to two targets.
        Assert.Equal(8, pipeline.IngestedCount);
        Assert.Equal(12, pipeline.Receipts.Count);
    }

    [Fact(Timeout = 10_000)]
    public async Task Source_failure_faults_the_run_instead_of_hanging()
    {
        await using var pipeline = new MessagePipeline(bufferCapacity: 2);

        var ex = await Assert.ThrowsAsync<IOException>(() =>
            pipeline.RunAsync(GenerateMessagesAsync(10, failAfter: 3, ct: Ct), ["a"], Ct));

        Assert.Equal("Upstream connection dropped.", ex.Message);
        Assert.Equal(3, pipeline.IngestedCount);
    }

    [Fact(Timeout = 10_000)]
    public async Task Delivery_failure_cancels_ingestion_and_surfaces_the_real_error()
    {
        await using var pipeline = new MessagePipeline(bufferCapacity: 2);

        // 1000 messages would take 30 s to ingest; the run must stop early.
        var ex = await Assert.ThrowsAsync<IOException>(() =>
            pipeline.RunAsync(
                GenerateMessagesAsync(1000, ct: Ct),
                ["a", DeliveryStage.OfflineTarget],
                Ct));

        Assert.Contains(DeliveryStage.OfflineTarget, ex.Message);
        Assert.True(pipeline.IngestedCount < 1000);
    }

    [Fact(Timeout = 10_000)]
    public async Task Caller_cancellation_surfaces_as_OperationCanceledException()
    {
        await using var pipeline = new MessagePipeline(bufferCapacity: 2);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        cts.CancelAfter(150);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            pipeline.RunAsync(GenerateMessagesAsync(1000, ct: cts.Token), ["a"], cts.Token));
    }

    [Fact(Timeout = 10_000)]
    public async Task Transformed_messages_cannot_mutate_each_others_transform_list()
    {
        var source = Channel.CreateUnbounded<ChatMessage>();
        source.Writer.TryWrite(ChatMessage.Create("a", "one", "c"));
        source.Writer.TryWrite(ChatMessage.Create("b", "two", "c"));
        source.Writer.Complete();

        var results = new List<ProcessedMessage>();
        await foreach (var m in TransformationStage.TransformAsync(source.Reader.ReadAllAsync(Ct), Ct))
            results.Add(m);

        Assert.Equal(2, results.Count);
        // ImmutableArray has no setter or indexer assignment: the type itself
        // rules out the shared-mutable-array bug.
        Assert.IsType<ImmutableArray<string>>(results[0].AppliedTransforms);
        Assert.Equal(["sanitize", "format", "enrich"], results[1].AppliedTransforms);
    }
}
