using FluentAssertions;
using RateLimiter.Domain.Entities;
using RateLimiter.Domain.Enums;
using RateLimiter.Infrastructure.Services;
using RateLimiter.Infrastructure.Tests.Fixtures;
using Xunit;

namespace RateLimiter.Infrastructure.Tests.Services;

public sealed class RedisRateLimiterTests : IClassFixture<RedisTestFixture>
{
    private readonly RedisRateLimiter _rateLimiter;

    public RedisRateLimiterTests(RedisTestFixture fixture)
    {
        _rateLimiter = new RedisRateLimiter(fixture.ConnectionFactory);
    }

    [Fact]
    public async Task SlidingWindow_Should_Block_After_Limit_Reached()
    {
        var policy = new RateLimitPolicy(
            policyName: "sliding-test",
            permitLimit: 3,
            window: TimeSpan.FromSeconds(10),
            algorithm: RateLimitAlgorithm.SlidingWindow);

        var identifier = "user-1";

        for (int i = 0; i < 3; i++)
        {
            var result = await _rateLimiter.EvaluateAsync(identifier, policy);
            result.IsAllowed.Should().BeTrue();
        }

        var blocked = await _rateLimiter.EvaluateAsync(identifier, policy);

        blocked.IsAllowed.Should().BeFalse();
        blocked.Remaining.Should().Be(0);
    }

    [Fact]
    public async Task TokenBucket_Should_Block_When_Tokens_Exhausted()
    {
        var policy = new RateLimitPolicy(
            policyName: "token-test",
            permitLimit: 2,
            window: TimeSpan.FromSeconds(10),
            algorithm: RateLimitAlgorithm.TokenBucket,
            burstCapacity: 2);

        var identifier = "user-2";

        var first = await _rateLimiter.EvaluateAsync(identifier, policy);
        var second = await _rateLimiter.EvaluateAsync(identifier, policy);
        var third = await _rateLimiter.EvaluateAsync(identifier, policy);

        first.IsAllowed.Should().BeTrue();
        second.IsAllowed.Should().BeTrue();
        third.IsAllowed.Should().BeFalse();
    }
}