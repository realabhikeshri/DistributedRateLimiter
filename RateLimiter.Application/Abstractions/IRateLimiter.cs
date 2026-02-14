using RateLimiter.Domain.Entities;
using RateLimiter.Domain.ValueObjects;

namespace RateLimiter.Application.Abstractions {
    public interface IRateLimiter
    {
        Task<RateLimitResult> EvaluateAsync(
            string identifier,
            RateLimitPolicy policy,
            CancellationToken cancellationToken = default);
    }
}

