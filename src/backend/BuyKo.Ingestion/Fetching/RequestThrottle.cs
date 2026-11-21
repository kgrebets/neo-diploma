using System.Collections.Concurrent;
using BuyKo.Ingestion.Configuration;

namespace BuyKo.Ingestion.Fetching;

/// <summary>
/// Spaces out requests to the same host: the next one starts no sooner than the interval after the previous start.
/// Shared by the whole process (singleton), so retries and parallel callers also wait their turn.
/// </summary>
internal sealed class RequestThrottle(TimeProvider time)
{
    private readonly ConcurrentDictionary<string, HostSlot> hosts = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="minInterval">Raised to <see cref="IngestionLimits.MinRequestDelay"/> if smaller.</param>
    public async Task WaitTurnAsync(string host, TimeSpan minInterval, CancellationToken ct)
    {
        var interval = minInterval < IngestionLimits.MinRequestDelay ? IngestionLimits.MinRequestDelay : minInterval;
        var slot = hosts.GetOrAdd(host, _ => new HostSlot());

        await slot.Gate.WaitAsync(ct);
        try
        {
            if (slot.LastRequestAt is { } last)
            {
                var wait = last + interval - time.GetUtcNow();
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, time, ct);
                }
            }

            slot.LastRequestAt = time.GetUtcNow();
        }
        finally
        {
            slot.Gate.Release();
        }
    }

    private sealed class HostSlot
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public DateTimeOffset? LastRequestAt { get; set; }
    }
}
