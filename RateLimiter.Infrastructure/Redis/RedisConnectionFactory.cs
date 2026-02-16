using Microsoft.Extensions.Options;
using RateLimiter.Infrastructure.Configuration;
using StackExchange.Redis;

namespace RateLimiter.Infrastructure.Redis;

public sealed class RedisConnectionFactory : IDisposable
{
    private readonly ConnectionMultiplexer _connection;

    public RedisConnectionFactory(IOptions<RedisOptions> options)
    {
        var configuration = ConfigurationOptions.Parse(options.Value.ConnectionString);

        // 🔥 PERFORMANCE TUNING
        configuration.AbortOnConnectFail = false;
        configuration.ConnectRetry = 5;
        configuration.ConnectTimeout = 5000;
        configuration.SyncTimeout = 5000;
        configuration.AsyncTimeout = 5000;

        // Allow more concurrent operations
        configuration.KeepAlive = 30;

        // Recommended for high throughput
        configuration.AllowAdmin = false;
        configuration.ReconnectRetryPolicy = new ExponentialRetry(5000);

        _connection = ConnectionMultiplexer.Connect(configuration);
    }

    public IDatabase GetDatabase()
    {
        return _connection.GetDatabase();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}