namespace Infrastructure.Outbox;

public static class OutboxRetryPolicy
{
    private const double JitterRange = 0.2;

    private static readonly TimeSpan[] Delays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2)
    ];

    public static TimeSpan GetDelay(int attempts)
    {
        var step = Math.Min(attempts, Delays.Length);
        var baseDelay = Delays[step - 1];

        var minFactor = 1 - JitterRange;
        var jitter = Random.Shared.NextDouble() * 2 * JitterRange;
        var jitterFactor = minFactor + jitter;

        return baseDelay * jitterFactor;
    }
}
