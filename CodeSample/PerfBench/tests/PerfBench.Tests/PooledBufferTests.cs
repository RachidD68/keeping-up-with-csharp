using System.Buffers;
using PerfBench.Models;
using PerfBench.Theme6_Memory;
using PerfBench.Theme6_Memory.MemoryT;
using Xunit;

namespace PerfBench.Tests;

/// <summary>
/// Edge cases for the Theme 6 pooled-buffer samples: pooled memory is not
/// cleared, and an empty input must not turn into 0 / 0 (NaN).
/// </summary>
public sealed class PooledBufferTests
{
    private static SensorReading[] Readings(params double[] values) =>
        [.. values.Select((v, i) => SensorReading.Create(i, v))];

    [Fact]
    public async Task Batch_average_ignores_stale_pooled_memory()
    {
        // Dirty the shared pool the way an earlier caller would.
        for (int i = 0; i < 8; i++)
        {
            using var dirty = MemoryPool<double>.Shared.Rent(64);
            dirty.Memory.Span.Fill(999);
        }

        // Fewer readings than the batch size: only three slots are real data.
        double avg = await AsyncMemoryProcessorDemo.ProcessSensorBatchAsync(
            Readings(1, 2, 3), batchSize: 64);

        Assert.Equal(2.0, avg);
    }

    [Fact]
    public async Task Batch_average_of_nothing_is_zero_not_NaN()
    {
        Assert.Equal(0.0, await AsyncMemoryProcessorDemo.ProcessSensorBatchAsync([], batchSize: 10));
        Assert.Equal(0.0, await AsyncMemoryProcessorDemo.ProcessSensorBatchAsync(Readings(5), batchSize: 0));
    }

    [Fact]
    public void Pooled_average_of_no_readings_is_zero_not_NaN()
        => Assert.Equal(0.0, PooledProcessingDemo.ProcessSensorBatchPooled([]));

    [Fact]
    public void Pooled_average_uses_only_the_requested_length()
        => Assert.Equal(2.5, PooledProcessingDemo.ProcessSensorBatchPooled(Readings(1, 2, 3, 4)));

    [Fact]
    public void Brightness_of_no_pixels_is_zero_not_NaN()
        => Assert.Equal(0f, StackAllocDemoRunner.ComputeAverageBrightnessSafe([]));

    [Theory]
    [InlineData(8)]      // stackalloc path
    [InlineData(1000)]   // ArrayPool path (above the 256 threshold)
    public void Brightness_is_the_same_on_both_paths(int count)
    {
        var pixels = Enumerable.Repeat(new Pixel(255, 255, 255), count).ToArray();

        Assert.Equal(pixels[0].Brightness,
            StackAllocDemoRunner.ComputeAverageBrightnessSafe(pixels), precision: 4);
    }
}
