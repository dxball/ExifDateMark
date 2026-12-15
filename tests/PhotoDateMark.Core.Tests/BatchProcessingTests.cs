using PhotoDateMark.Core;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class BatchProcessingTests
{
    [Fact]
    public void EstimateMemory_UsesSixteenBytesPerPixel()
    {
        Assert.Equal(6000L * 4000 * 16, BatchPlanner.EstimateMemoryBytes(6000, 4000));
    }

    [Fact]
    public void MaxConcurrency_CapsAtFourAndSerializesHugePhotos()
    {
        Assert.Equal(4, BatchPlanner.CalculateMaxConcurrency([(1000, 1000), (1200, 900)]));
        Assert.Equal(1, BatchPlanner.CalculateMaxConcurrency([(20000, 10000)]));
    }

    [Fact]
    public async Task WeightedSemaphore_BlocksUntilMemoryIsReleased()
    {
        var gate = new WeightedSemaphore(capacity: 100, maxConcurrent: 4);
        using var first = await gate.AcquireAsync(80, CancellationToken.None);
        var secondTask = gate.AcquireAsync(80, CancellationToken.None);

        await Task.Delay(50);
        Assert.False(secondTask.IsCompleted);

        first.Dispose();
        using var second = await secondTask.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void CsvReport_EscapesCommasQuotesAndNewlines()
    {
        var entry = new ProcessingReportEntry(
            @"C:\Photos\a,b.jpg",
            new DateTime(2026, 12, 15, 21, 30, 45),
            @"C:\Photos\a,b_timestamp.jpg",
            "Failed",
            "bad \"file\"\nretry");

        var csv = ProcessingReport.ToCsv([entry]);

        Assert.Contains("OriginalPath,ExifTime,OutputPath,Result,Error", csv);
        Assert.Contains("\"C:\\Photos\\a,b.jpg\"", csv);
        Assert.Contains("\"bad \"\"file\"\"\nretry\"", csv);
    }
}
