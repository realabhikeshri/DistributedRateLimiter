using Prometheus;

namespace RateLimiter.API.Metrics;

public static class RateLimiterMetrics
{
    public static readonly Counter RequestsTotal =
        Prometheus.Metrics.CreateCounter(
            "requests_total",
            "Total number of HTTP requests",
            new CounterConfiguration
            {
                LabelNames = new[] { "endpoint", "method" }
            });

    public static readonly Counter RateLimitedTotal =
        Prometheus.Metrics.CreateCounter(
            "rate_limited_total",
            "Total number of rate limited requests",
            new CounterConfiguration
            {
                LabelNames = new[] { "endpoint", "identifier" }
            });

    public static readonly Histogram RequestDuration =
        Prometheus.Metrics.CreateHistogram(
            "request_duration_seconds",
            "HTTP request duration in seconds",
            new HistogramConfiguration
            {
                LabelNames = new[] { "endpoint", "method" },
                Buckets = Histogram.ExponentialBuckets(0.001, 2, 10)
            });
}