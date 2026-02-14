using RateLimiter.Domain.Enums;

namespace RateLimiter.Domain.Entities;

public sealed class RateLimitPolicy
{
    public string PolicyName { get; private set; }
    public int PermitLimit { get; private set; }
    public TimeSpan Window { get; private set; }
    public int? BurstCapacity { get; private set; }
    public RateLimitAlgorithm Algorithm { get; private set; }

    public RateLimitPolicy(
        string policyName,
        int permitLimit,
        TimeSpan window,
        RateLimitAlgorithm algorithm,
        int? burstCapacity = null)
    {
        if (string.IsNullOrWhiteSpace(policyName))
            throw new ArgumentException("Policy name is required.");

        if (permitLimit <= 0)
            throw new ArgumentException("Permit limit must be positive.");

        PolicyName = policyName;
        PermitLimit = permitLimit;
        Window = window;
        Algorithm = algorithm;
        BurstCapacity = burstCapacity;
    }
}