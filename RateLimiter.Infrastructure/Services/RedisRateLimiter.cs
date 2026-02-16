using RateLimiter.Domain.Entities;
using RateLimiter.Domain.Enums;
using RateLimiter.Application.Abstractions;
using RateLimiter.Domain.ValueObjects;
using RateLimiter.Infrastructure.Redis;
using StackExchange.Redis;

namespace RateLimiter.Infrastructure.Services;

public sealed class RedisRateLimiter : IRateLimiter
{
    private readonly IDatabase _database;

    public RedisRateLimiter(RedisConnectionFactory connectionFactory)
    {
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

                _ => throw new NotSupportedException()
            };
        }
        catch (RedisConnectionException)
        {
            // Fail-open
            return new RateLimitResult(
                true,
                policy.PermitLimit,
                DateTimeOffset.UtcNow.Add(policy.Window));
        }
    }

    private async Task<RateLimitResult> EvaluateSlidingWindowAsync(
        string identifier,
        RateLimitPolicy policy)
    {
        var key = (RedisKey)$"rate_limit:sw:{policy.PolicyName}:{identifier}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var windowMs = (long)policy.Window.TotalMilliseconds;

        var result = (RedisResult[])await _database.ScriptEvaluateAsync(
            SlidingWindowScript.Script, // 🔥 raw script string
            new RedisKey[] { key },
            new RedisValue[]
            {
                windowMs,
                policy.PermitLimit,
                now
            });

        var allowed = (long)result[0] == 1L;
        var remaining = (int)(long)result[1];

        return new RateLimitResult(
            allowed,
            remaining,
            DateTimeOffset.UtcNow.Add(policy.Window));
    }

    private async Task<RateLimitResult> EvaluateTokenBucketAsync(
        string identifier,
        RateLimitPolicy policy)
    {
        var key = (RedisKey)$"rate_limit:tb:{policy.PolicyName}:{identifier}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var capacity = policy.BurstCapacity ?? policy.PermitLimit;
        var windowMs = (long)policy.Window.TotalMilliseconds;

        // milliseconds per token (integer math)
        var refillInterval = windowMs / policy.PermitLimit;

        var result = (RedisResult[])await _database.ScriptEvaluateAsync(
            TokenBucketScript.Script, // 🔥 raw script string
            new RedisKey[] { key },
            new RedisValue[]
            {
                capacity,
                refillInterval,
                now,
                1
            });

        var allowed = (long)result[0] == 1L;
        var remaining = (int)(long)result[1];

        return new RateLimitResult(
            allowed,
            remaining,
            DateTimeOffset.UtcNow.Add(policy.Window));
    }
}