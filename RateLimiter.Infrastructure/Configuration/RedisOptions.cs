namespace RateLimiter.Infrastructure.Configuration;

public sealed class RedisOptions
{
    public string ConnectionString { get; set; } = string.Empty;
}