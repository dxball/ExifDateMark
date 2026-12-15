using PhotoDateMark.Core;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class ProgressEstimatorTests
{
    [Fact]
    public void EstimateRemaining_ReturnsNullBeforeFirstItem()
    {
        Assert.Null(ProgressEstimator.EstimateRemaining(TimeSpan.FromSeconds(10), 0, 10));
    }

    [Fact]
    public void EstimateRemaining_UsesAverageTimePerItem()
    {
        var eta = ProgressEstimator.EstimateRemaining(TimeSpan.FromSeconds(30), 3, 10);

        Assert.Equal(TimeSpan.FromSeconds(70), eta);
    }

    [Fact]
    public void EstimateRemaining_ReturnsZeroWhenComplete()
    {
        Assert.Equal(
            TimeSpan.Zero,
            ProgressEstimator.EstimateRemaining(TimeSpan.FromSeconds(30), 10, 10));
    }
}
