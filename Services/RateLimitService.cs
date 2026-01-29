using StackExchange.Redis;

namespace ApiGateway.Services;

/// <summary>
/// Redis-backed rate limiting service
/// </summary>
public interface IRateLimitService
{
    Task<RateLimitResult> CheckRateLimitAsync(string userId, int limitPerMinute);
    Task<int> GetCurrentCountAsync(string userId);
    Task ResetRateLimitAsync(string userId);
}

public class RateLimitResult
{
    public bool IsAllowed { get; set; }
    public int CurrentCount { get; set; }
    public int Limit { get; set; }
    public int Remaining { get; set; }
    public TimeSpan RetryAfter { get; set; }
}

public class RateLimitService : IRateLimitService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RateLimitService> _logger;
    private const string KeyPrefix = "ratelimit:";

    public RateLimitService(IConnectionMultiplexer redis, ILogger<RateLimitService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    /// <summary>
    /// Check if a request should be rate limited
    /// </summary>
    public async Task<RateLimitResult> CheckRateLimitAsync(string userId, int limitPerMinute)
    {
        var db = _redis.GetDatabase();
        var key = $"{KeyPrefix}{userId}";

        try
        {
            // Use Redis INCR with TTL for sliding window
            var count = await db.StringIncrementAsync(key);
            
            // Set expiry on first request
            if (count == 1)
            {
                await db.KeyExpireAsync(key, TimeSpan.FromMinutes(1));
            }

            var isAllowed = count <= limitPerMinute;
            var ttl = await db.KeyTimeToLiveAsync(key) ?? TimeSpan.FromMinutes(1);

            return new RateLimitResult
            {
                IsAllowed = isAllowed,
                CurrentCount = (int)count,
                Limit = limitPerMinute,
                Remaining = Math.Max(0, limitPerMinute - (int)count),
                RetryAfter = isAllowed ? TimeSpan.Zero : ttl
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis rate limit check failed, allowing request for user {UserId}", userId);
            // Fail open - if Redis is down, allow the request
            return new RateLimitResult
            {
                IsAllowed = true,
                CurrentCount = 0,
                Limit = limitPerMinute,
                Remaining = limitPerMinute,
                RetryAfter = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Get current request count for a user
    /// </summary>
    public async Task<int> GetCurrentCountAsync(string userId)
    {
        var db = _redis.GetDatabase();
        var key = $"{KeyPrefix}{userId}";

        try
        {
            var value = await db.StringGetAsync(key);
            return value.HasValue ? (int)value : 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Reset rate limit for a user (admin function)
    /// </summary>
    public async Task ResetRateLimitAsync(string userId)
    {
        var db = _redis.GetDatabase();
        var key = $"{KeyPrefix}{userId}";

        try
        {
            await db.KeyDeleteAsync(key);
            _logger.LogInformation("Rate limit reset for user {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset rate limit for user {UserId}", userId);
        }
    }
}
