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

    public static TimeSpan GetDelay(int attempts, double random)
    {
        var baseDelay = Delays[Math.Clamp(attempts, 1, Delays.Length) - 1];
        var jitterFactor = 1 - JitterRange + random * 2 * JitterRange;

        return baseDelay * jitterFactor;
    }
}
