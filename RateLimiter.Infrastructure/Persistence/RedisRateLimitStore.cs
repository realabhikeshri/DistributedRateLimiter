using RateLimiter.Application.Abstractions;
using RateLimiter.Infrastructure.Redis;
using StackExchange.Redis;

namespace RateLimiter.Infrastructure.Persistence;

public sealed class RedisRateLimitStore : IRateLimitStore
{
    private readonly IDatabase _database;

    public RedisRateLimitStore(RedisConnectionFactory factory)
    {
        _database = factory.GetDatabase();
    }

    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var value = await _database.StringGetAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    public async Task SetAsync(
        string key,
        string value,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default)
    {
        await _database.StringSetAsync(
            key,
            value,
            expiry: expiry,
            when: When.Always,
            flags: CommandFlags.None);
    }

    public async Task<long> IncrementAsync(
        string key,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default)
    {
        var value = await _database.StringIncrementAsync(key);

        if (expiry.HasValue)
        {
            await _database.KeyExpireAsync(
                key,
                expiry.Value,
                flags: CommandFlags.None);
        }

        return value;
    }

    public async Task<bool> KeyExistsAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        return await _database.KeyExistsAsync(key);
    }
}