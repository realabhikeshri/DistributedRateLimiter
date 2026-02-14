using Microsoft.Extensions.Options;
using RateLimiter.Infrastructure.Configuration;
using StackExchange.Redis;

namespace RateLimiter.Infrastructure.Redis;

public sealed class RedisConnectionFactory : IDisposable
{
    private readonly Lazy<ConnectionMultiplexer> _connection;

    public RedisConnectionFactory(IOptions<RedisOptions> options)
    {
        _connection = new Lazy<ConnectionMultiplexer>(() =>
            ConnectionMultiplexer.Connect(options.Value.ConnectionString));
    }

    public IDatabase GetDatabase() => _connection.Value.GetDatabase();

    public void Dispose()
    {
        if (_connection.IsValueCreated)
            _connection.Value.Dispose();
    }
}