using System.Security.Claims;
using ApiGateway.Auth;
using ApiGateway.Services;

namespace ApiGateway.Middleware;

/// <summary>
/// Middleware for enforcing rate limits using Redis
/// </summary>
public class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitMiddleware> _logger;

    public RateLimitMiddleware(RequestDelegate next, ILogger<RateLimitMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IRateLimitService rateLimitService)
    {
        // Skip rate limiting for health checks and swagger
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        if (path.Contains("/health") || path.Contains("/swagger"))
        {
            await _next(context);
            return;
        }

        // Get user identity
        var userId = GetUserId(context);
        if (string.IsNullOrEmpty(userId))
        {
            userId = GetClientIp(context); // Use IP for anonymous users
        }

        // Determine rate limit based on user role
        var role = context.User.FindFirst(ClaimTypes.Role)?.Value ?? "Anonymous";
        var baseLimit = GetBaseLimitFromClaims(context) ?? 60;
        var multiplier = RbacPolicies.GetRateLimitMultiplier(role);
        var effectiveLimit = baseLimit * multiplier;

        // Check rate limit
        var result = await rateLimitService.CheckRateLimitAsync(userId, effectiveLimit);

        // Add rate limit headers
        context.Response.Headers["X-RateLimit-Limit"] = result.Limit.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = result.Remaining.ToString();
        context.Response.Headers["X-RateLimit-Reset"] = ((int)result.RetryAfter.TotalSeconds).ToString();

        if (!result.IsAllowed)
        {
            _logger.LogWarning("Rate limit exceeded for user {UserId}. Count: {Count}/{Limit}", 
                userId, result.CurrentCount, result.Limit);

            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = ((int)result.RetryAfter.TotalSeconds).ToString();
            
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Rate limit exceeded",
                message = $"You have exceeded {result.Limit} requests per minute. Please try again later.",
                retryAfterSeconds = (int)result.RetryAfter.TotalSeconds
            });
            return;
        }

        await _next(context);
    }

    private static string? GetUserId(HttpContext context)
    {
        return context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? context.User.FindFirst(ClaimTypes.Name)?.Value;
    }

    private static string GetClientIp(HttpContext context)
    {
        // Check for forwarded headers (behind load balancer)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            return forwardedFor.Split(',')[0].Trim();
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static int? GetBaseLimitFromClaims(HttpContext context)
    {
        var rateLimitClaim = context.User.FindFirst("rate_limit")?.Value;
        if (int.TryParse(rateLimitClaim, out var limit))
        {
            return limit;
        }
        return null;
    }
}

/// <summary>
/// Extension methods for rate limit middleware
/// </summary>
public static class RateLimitMiddlewareExtensions
{
    public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RateLimitMiddleware>();
    }
}
