using RateLimiter.Domain.Entities;
using RateLimiter.Domain.Enums;
using RateLimiter.Application.Abstractions;
using RateLimiter.Domain.ValueObjects;
using RateLimiter.Infrastructure.Redis;
using StackExchange.Redis;

namespace RateLimiter.Infrastructure.Services;

public sealed class RedisRateLimiter : IRateLimiter
{
    private readonly RedisConnectionFactory _connectionFactory;
    private readonly IDatabase _database;

    public RedisRateLimiter(RedisConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
        _database = connectionFactory.GetDatabase();
    }

    public async Task<RateLimitResult> EvaluateAsync(
        string identifier,
        RateLimitPolicy policy,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return policy.Algorithm switch
            {
                RateLimitAlgorithm.TokenBucket =>
                    await EvaluateTokenBucketAsync(identifier, policy),

                RateLimitAlgorithm.SlidingWindow =>
                    await EvaluateSlidingWindowAsync(identifier, policy),

                _ => throw new NotSupportedException("Unsupported algorithm")
            };
        }
        catch (RedisConnectionException)
        {
            // Graceful degradation
            // Fail-open strategy (configurable later)
            return new RateLimitResult(
                isAllowed: true,
                remaining: policy.PermitLimit,
                resetTime: DateTimeOffset.UtcNow.Add(policy.Window));
        }
    }

    private async Task<RateLimitResult> EvaluateSlidingWindowAsync(
    string identifier,
    RateLimitPolicy policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        ArgumentNullException.ThrowIfNull(policy);

        var key = $"rate_limit:sw:{policy.PolicyName}:{identifier}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var redisResult = await _database.ScriptEvaluateAsync(
            SlidingWindowScript.Script,
            new RedisKey[] { key },
            new RedisValue[]
            {
            (int)policy.Window.TotalSeconds,
            policy.PermitLimit,
            now
            });

        if (redisResult.IsNull)
            throw new InvalidOperationException("Redis returned null for sliding window script.");

        var resultArray = (RedisResult[])redisResult;

        if (resultArray.Length < 2)
            throw new InvalidOperationException("Invalid Redis sliding window response.");

        var allowed = (long)resultArray[0] == 1L;
        var remaining = Convert.ToInt32(resultArray[1]);

        return new RateLimitResult(
            allowed,
            remaining,
            DateTimeOffset.UtcNow.Add(policy.Window));
    }

    private async Task<RateLimitResult> EvaluateTokenBucketAsync(
    string identifier,
    RateLimitPolicy policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        ArgumentNullException.ThrowIfNull(policy);

        var key = $"rate_limit:tb:{policy.PolicyName}:{identifier}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var capacity = policy.BurstCapacity ?? policy.PermitLimit;
        var refillRate = (double)policy.PermitLimit / policy.Window.TotalSeconds;

        var redisResult = await _database.ScriptEvaluateAsync(
            TokenBucketScript.Script,
            new RedisKey[] { key },
            new RedisValue[]
            {
            capacity,
            refillRate,
            now,
            1
            });

        if (redisResult.IsNull)
            throw new InvalidOperationException("Redis returned null for token bucket script.");

        var resultArray = (RedisResult[])redisResult;

        if (resultArray.Length < 2)
            throw new InvalidOperationException("Invalid Redis token bucket response.");

        var allowed = (long)resultArray[0] == 1L;

        var remainingRaw = Convert.ToDouble(resultArray[1]);
        var remaining = (int)Math.Floor(remainingRaw);

        return new RateLimitResult(
            allowed,
            remaining,
            DateTimeOffset.UtcNow.Add(policy.Window));
    }
}
