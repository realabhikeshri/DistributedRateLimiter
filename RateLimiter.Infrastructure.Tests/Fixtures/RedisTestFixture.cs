using Microsoft.Extensions.Options;
using RateLimiter.Infrastructure.Configuration;
using RateLimiter.Infrastructure.Redis;
using StackExchange.Redis;
using Xunit;

namespace RateLimiter.Infrastructure.Tests.Fixtures;

public sealed class RedisTestFixture : IAsyncLifetime
{
    public RedisConnectionFactory ConnectionFactory { get; private set; } = null!;
    public IDatabase Database { get; private set; } = null!;

    private const string ConnectionString = "localhost:6379,allowAdmin=true";

    public async Task InitializeAsync()
    {
        var options = Options.Create(new RedisOptions
        {
            ConnectionString = ConnectionString
        });

        ConnectionFactory = new RedisConnectionFactory(options);

        Database = ConnectionFactory.GetDatabase();

        // Ensure clean DB before tests
        var mux = await ConnectionMultiplexer.ConnectAsync(ConnectionString);
        await mux.GetServer("localhost", 6379).FlushDatabaseAsync();
        await mux.CloseAsync();
    }

    public async Task DisposeAsync()
    {
        var mux = await ConnectionMultiplexer.ConnectAsync(ConnectionString);
        await mux.GetServer("localhost", 6379).FlushDatabaseAsync();
        await mux.CloseAsync();

        ConnectionFactory.Dispose();
    }
}