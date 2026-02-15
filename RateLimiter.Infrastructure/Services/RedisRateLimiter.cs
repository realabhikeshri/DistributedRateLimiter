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

    private readonly LoadedLuaScript _slidingScript;
    private readonly LoadedLuaScript _tokenBucketScript;

    public RedisRateLimiter(RedisConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;

        var multiplexer = connectionFactory
            .GetDatabase()
            .Multiplexer;

        _database = multiplexer.GetDatabase();

        var endpoint = multiplexer.GetEndPoints().First();
        var server = multiplexer.GetServer(endpoint);

        _slidingScript = LuaScript
            .Prepare(SlidingWindowScript.Script)
            .Load(server);

        _tokenBucketScript = LuaScript
            .Prepare(TokenBucketScript.Script)
            .Load(server);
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
        var key = $"rate_limit:sw:{policy.PolicyName}:{identifier}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var redisResult = await _slidingScript.EvaluateAsync(
            _database,
            new
            {
                key = (RedisKey)key,
                window = (long)policy.Window.TotalMilliseconds,
                limit = policy.PermitLimit,
                now = now
            });

        var resultArray = (RedisResult[])redisResult;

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
        var key = $"rate_limit:tb:{policy.PolicyName}:{identifier}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var capacity = policy.BurstCapacity ?? policy.PermitLimit;
        var refillRate = (double)policy.PermitLimit / policy.Window.TotalSeconds;

        var redisResult = await _tokenBucketScript.EvaluateAsync(
            _database,
            new
            {
                key = (RedisKey)key,
                capacity = capacity,
                refillRate = refillRate,
                now = now,
                requested = 1
            });

        var resultArray = (RedisResult[])redisResult;

        var allowed = (long)resultArray[0] == 1L;

        var remainingRaw = Convert.ToDouble(resultArray[1]);
        var remaining = (int)Math.Floor(remainingRaw);

        return new RateLimitResult(
            allowed,
            remaining,
            DateTimeOffset.UtcNow.Add(policy.Window));
    }
}