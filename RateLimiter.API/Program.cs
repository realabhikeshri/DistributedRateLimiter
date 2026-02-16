using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Prometheus;
using RateLimiter.API.Middleware;
using RateLimiter.Application.Abstractions;
using RateLimiter.Infrastructure.Configuration;
using RateLimiter.Infrastructure.Redis;
using RateLimiter.Infrastructure.Services;
using System.Threading;

var builder = WebApplication.CreateBuilder(args);

//
// ? Kestrel configuration for high concurrency
//
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8080);

    options.Limits.MaxConcurrentConnections = 10000;
    options.Limits.MaxConcurrentUpgradedConnections = 10000;
    options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
});

//
// ? Aggressive ThreadPool preallocation
//
ThreadPool.SetMinThreads(2000, 2000);

//
// ? Logging
//
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

//
// ? Controllers
//
builder.Services.AddControllers();

//
// ? Redis configuration binding
//
builder.Services.Configure<RedisOptions>(
    builder.Configuration.GetSection("Redis"));

//
// ? Singleton Redis connection
//
builder.Services.AddSingleton<RedisConnectionFactory>();

//
// ? Singleton RateLimiter
//
builder.Services.AddSingleton<IRateLimiter, RedisRateLimiter>();

//
// ? Swagger
//
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddRateLimiter(options =>
{
    options.AddConcurrencyLimiter("global", opt =>
    {
        opt.PermitLimit = 500;
        opt.QueueLimit = 0; // No queue
    });
});
var app = builder.Build();

var logger = app.Services.GetRequiredService<ILoggerFactory>()
    .CreateLogger("Startup");

logger.LogInformation("Application starting...");
logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//
// ? Middleware pipeline
//
app.UseHttpMetrics();
app.UseMiddleware<RateLimitingMiddleware>();

app.MapControllers();
app.MapMetrics();
app.UseRateLimiter();
app.MapGet("/health", () => Results.Ok("Healthy"));

logger.LogInformation("Application started successfully.");

app.Run();