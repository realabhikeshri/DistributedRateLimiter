using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Prometheus;
using RateLimiter.API.Middleware;
using RateLimiter.Application.Abstractions;
using RateLimiter.Infrastructure.Configuration;
using RateLimiter.Infrastructure.Redis;
using RateLimiter.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

//
// Logging
//
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

//
// Controllers
//
builder.Services.AddControllers();

//
// Redis Configuration using IOptions<RedisOptions>
//
builder.Services.Configure<RedisOptions>(
    builder.Configuration.GetSection("Redis"));

// Register RedisConnectionFactory as singleton
builder.Services.AddSingleton<RedisConnectionFactory>();

//
// ? IMPORTANT CHANGE: Rate Limiter must be Singleton
//
builder.Services.AddSingleton<IRateLimiter, RedisRateLimiter>();

//
// Swagger
//
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

//
// Development tools
//
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//
// Prometheus metrics
//
app.UseRouting();
app.UseHttpMetrics();

//
// Custom rate limiting middleware
//
app.UseMiddleware<RateLimitingMiddleware>();

app.MapControllers();
app.MapMetrics();

app.Run();