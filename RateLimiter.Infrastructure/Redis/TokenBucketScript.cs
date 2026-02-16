namespace RateLimiter.Infrastructure.Redis;

public static class TokenBucketScript
{
    public const string Script = @"
local key = KEYS[1]

local capacity = tonumber(ARGV[1])
local refillInterval = tonumber(ARGV[2])  -- milliseconds per token
local now = tonumber(ARGV[3])
local requested = tonumber(ARGV[4])

local data = redis.call('HMGET', key, 'tokens', 'timestamp')
local tokens = tonumber(data[1])
local lastRefill = tonumber(data[2])

if tokens == nil then
    tokens = capacity
    lastRefill = now
end

-- Calculate how many tokens to add (integer math only)
local delta = math.max(0, now - lastRefill)

local tokensToAdd = math.floor(delta / refillInterval)

if tokensToAdd > 0 then
    tokens = math.min(capacity, tokens + tokensToAdd)
    lastRefill = lastRefill + (tokensToAdd * refillInterval)
end

local allowed = 0

if tokens >= requested then
    tokens = tokens - requested
    allowed = 1
end

redis.call('HMSET', key, 'tokens', tokens, 'timestamp', lastRefill)
redis.call('EXPIRE', key, 3600)

return {allowed, tokens}
";
}