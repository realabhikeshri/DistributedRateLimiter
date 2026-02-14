namespace RateLimiter.Domain.ValueObjects;

public sealed class RateLimitResult
{
    public bool IsAllowed { get; }
    public int Remaining { get; }
    public DateTimeOffset ResetTime { get; }

    public RateLimitResult(bool isAllowed, int remaining, DateTimeOffset resetTime)
    {
        IsAllowed = isAllowed;
        Remaining = remaining;
        ResetTime = resetTime;
    }
}