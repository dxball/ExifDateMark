using System.Text;

namespace PhotoDateMark.Core;

public static class BatchPlanner
{
    public const long MemoryBudgetBytes = 2L * 1024 * 1024 * 1024;
    public const int MaxConcurrentPhotos = 4;

    public static long EstimateMemoryBytes(int width, int height) =>
        Math.Max(1L, (long)Math.Max(1, width) * Math.Max(1, height) * 16L);

    public static int CalculateMaxConcurrency(IEnumerable<(int Width, int Height)> photos)
    {
        var estimates = photos.Select(photo => EstimateMemoryBytes(photo.Width, photo.Height)).ToArray();
        if (estimates.Length == 0)
        {
            return 1;
        }

        var largest = estimates.Max();
        var byMemory = (int)Math.Max(1, MemoryBudgetBytes / Math.Max(1, largest));
        return Math.Clamp(Math.Min(MaxConcurrentPhotos, byMemory), 1, MaxConcurrentPhotos);
    }
}

public sealed class WeightedSemaphore
{
    private readonly object _lock = new();
    private readonly long _capacity;
    private readonly int _maxConcurrent;
    private readonly Queue<Waiter> _waiters = new();
    private long _used;
    private int _running;

    public WeightedSemaphore(long capacity, int maxConcurrent)
    {
        _capacity = Math.Max(1, capacity);
        _maxConcurrent = Math.Max(1, maxConcurrent);
    }

    public Task<IDisposable> AcquireAsync(long weight, CancellationToken cancellationToken)
    {
        var normalizedWeight = Math.Clamp(weight, 1, _capacity);
        lock (_lock)
        {
            if (_waiters.Count == 0 && CanRun(normalizedWeight))
            {
                Reserve(normalizedWeight);
                return Task.FromResult<IDisposable>(new Releaser(this, normalizedWeight));
            }

            var waiter = new Waiter(normalizedWeight, cancellationToken);
            _waiters.Enqueue(waiter);
            if (cancellationToken.CanBeCanceled)
            {
                waiter.Registration = cancellationToken.Register(() => Cancel(waiter));
            }

            return waiter.Completion.Task;
        }
    }

    private bool CanRun(long weight) =>
        _running < _maxConcurrent && (_running == 0 || _used + weight <= _capacity);

    private void Reserve(long weight)
    {
        _used += weight;
        _running++;
    }

    private void Release(long weight)
    {
        List<Waiter> ready = [];
        lock (_lock)
        {
            _used -= weight;
            _running--;
            while (_waiters.Count > 0)
            {
                var next = _waiters.Peek();
                if (next.Completion.Task.IsCanceled)
                {
                    _waiters.Dequeue();
                    continue;
                }

                if (!CanRun(next.Weight))
                {
                    break;
                }

                _waiters.Dequeue();
                Reserve(next.Weight);
                ready.Add(next);
            }
        }

        foreach (var waiter in ready)
        {
            waiter.Registration.Dispose();
            waiter.Completion.TrySetResult(new Releaser(this, waiter.Weight));
        }
    }

    private void Cancel(Waiter waiter)
    {
        lock (_lock)
        {
            waiter.Completion.TrySetCanceled(waiter.CancellationToken);
        }
    }

    private sealed class Waiter(long weight, CancellationToken cancellationToken)
    {
        public long Weight { get; } = weight;
        public CancellationToken CancellationToken { get; } = cancellationToken;
        public TaskCompletionSource<IDisposable> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationTokenRegistration Registration { get; set; }
    }

    private sealed class Releaser(WeightedSemaphore owner, long weight) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                owner.Release(weight);
            }
        }
    }
}

public sealed record ProcessingReportEntry(
    string OriginalPath,
    DateTime? ExifTime,
    string? OutputPath,
    string Result,
    string? Error);

public static class ProcessingReport
{
    public static string ToCsv(IEnumerable<ProcessingReportEntry> entries, string languageCode = "en-US")
    {
        var builder = new StringBuilder();
        builder.AppendLine(languageCode switch { "zh-TW" => "原始路徑,EXIF 時間,輸出路徑,結果,錯誤", "ja-JP" => "元のパス,EXIF 日時,出力パス,結果,エラー", _ => "OriginalPath,ExifTime,OutputPath,Result,Error" });
        foreach (var entry in entries)
        {
            builder.AppendLine(string.Join(",", new[]
            {
                Escape(entry.OriginalPath),
                Escape(entry.ExifTime?.ToString("yyyy/MM/dd HH:mm:ss") ?? string.Empty),
                Escape(entry.OutputPath ?? string.Empty),
                Escape(languageCode switch { "zh-TW" => entry.Result switch { "Success" => "成功", "Failed" => "失敗", "Cancelled" => "已取消", _ => entry.Result }, "ja-JP" => entry.Result switch { "Success" => "成功", "Failed" => "失敗", "Cancelled" => "キャンセル", _ => entry.Result }, _ => entry.Result }),
                Escape(entry.Error ?? string.Empty),
            }));
        }

        return builder.ToString();
    }

    private static string Escape(string value)
    {
        return value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
