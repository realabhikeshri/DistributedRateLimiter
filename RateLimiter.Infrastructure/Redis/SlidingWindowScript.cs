namespace RateLimiter.Infrastructure.Redis;

public static class SlidingWindowScript
{
    public const string Script = @"
local key = KEYS[1]
local window = tonumber(ARGV[1])
local limit = tonumber(ARGV[2])
local now = tonumber(ARGV[3])

-- Remove expired entries
redis.call('ZREMRANGEBYSCORE', key, 0, now - window)

local current = redis.call('ZCARD', key)

if current < limit then
    -- Use unique member to prevent overwrite
    local member = now .. '-' .. redis.call('INCR', key .. ':counter')
    redis.call('ZADD', key, now, member)
    redis.call('PEXPIRE', key, window)
    redis.call('PEXPIRE', key .. ':counter', window)
    return {1, limit - current - 1}
else
    return {0, 0}
end
";
}