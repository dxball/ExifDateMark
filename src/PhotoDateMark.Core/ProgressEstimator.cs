namespace PhotoDateMark.Core;

public static class ProgressEstimator
{
    public static TimeSpan? EstimateRemaining(TimeSpan elapsed, int completed, int total)
    {
        if (total <= 0 || completed <= 0)
        {
            return null;
        }

        if (completed >= total)
        {
            return TimeSpan.Zero;
        }

        var averageTicks = elapsed.Ticks / (double)completed;
        return TimeSpan.FromTicks((long)(averageTicks * (total - completed)));
    }
}
