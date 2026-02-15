using RateLimiter.API.Metrics;
using RateLimiter.Application.Abstractions;
using RateLimiter.Domain.Entities;
using RateLimiter.Domain.Enums;
using RateLimiter.Domain.ValueObjects;
using Prometheus;

namespace RateLimiter.API.Middleware;

public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IRateLimiter rateLimiter)
    {
        var endpoint = context.Request.Path.Value ?? "unknown";
        var method = context.Request.Method;

        using var timer = RateLimiterMetrics.RequestDuration
            .WithLabels(endpoint, method)
            .NewTimer();

        RateLimiterMetrics.RequestsTotal
            .WithLabels(endpoint, method)
            .Inc();

        var identifier = ResolveClientIdentifier(context);

        var policy = new RateLimitPolicy(
            "global",
            10,
            TimeSpan.FromSeconds(10),
            RateLimitAlgorithm.TokenBucket,
            20
        );

        var result = await rateLimiter.EvaluateAsync(identifier, policy);

        AddRateLimitHeaders(context, result, policy);

        if (!result.IsAllowed)
        {
            RateLimiterMetrics.RateLimitedTotal
                .WithLabels(endpoint, identifier)
                .Inc();

            _logger.LogWarning(
                "Rate limit exceeded for {Identifier} on {Endpoint}",
                identifier,
                endpoint);

            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.Response.WriteAsync("Rate limit exceeded");
            return;
        }

        await _next(context);
    }

    private static string ResolveClientIdentifier(HttpContext context)
    {
        // ✅ PRIORITY 1: X-Client-Id header (used by load tests & API Gateway)
        if (context.Request.Headers.TryGetValue("X-Client-Id", out var clientId)
            && !string.IsNullOrWhiteSpace(clientId))
        {
            return clientId.ToString();
        }

        // ✅ PRIORITY 2: Authenticated user
        if (context.User.Identity?.IsAuthenticated == true)
        {
            return context.User.Identity?.Name ?? "anonymous";
        }

        // ✅ FALLBACK: IP address
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static void AddRateLimitHeaders(
        HttpContext context,
        RateLimitResult result,
        RateLimitPolicy policy)
    {
        context.Response.Headers["X-RateLimit-Limit"] =
            policy.PermitLimit.ToString();

        context.Response.Headers["X-RateLimit-Remaining"] =
            result.Remaining.ToString();

        var retryAfterSeconds = Math.Max(
            0,
            (int)Math.Ceiling(
                (result.ResetTime - DateTimeOffset.UtcNow).TotalSeconds));

        context.Response.Headers["Retry-After"] =
            retryAfterSeconds.ToString();
    }
}