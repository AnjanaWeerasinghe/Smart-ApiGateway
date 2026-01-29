using System.Diagnostics;
using System.Security.Claims;
using ApiGateway.Auth;
using ApiGateway.Models;
using ApiGateway.Services;

namespace ApiGateway.Middleware;

/// <summary>
/// Middleware for tracking API usage costs
/// </summary>
public class CostTrackingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CostTrackingMiddleware> _logger;

    public CostTrackingMiddleware(RequestDelegate next, ILogger<CostTrackingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context, 
        IUsageService usageService,
        ICostCalculator costCalculator)
    {
        // Skip tracking for health checks and swagger
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        if (path.Contains("/health") || path.Contains("/swagger") || path.Contains("/auth"))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var originalPath = context.Request.Path.Value ?? "";

        // Execute the request
        await _next(context);

        stopwatch.Stop();

        // Record usage after request completes
        try
        {
            var userId = GetUserId(context) ?? "anonymous";
            var role = context.User.FindFirst(ClaimTypes.Role)?.Value ?? "Free";
            
            // Get difficulty from context (set by DifficultyScoringMiddleware)
            var difficulty = context.Items.TryGetValue("RequestDifficulty", out var diff) 
                ? (int)diff! 
                : 3;

            // Get routed cluster from context
            var routedCluster = context.Items.TryGetValue("RoutedCluster", out var cluster)
                ? cluster?.ToString() ?? "unknown"
                : "unknown";

            // Calculate cost
            var cost = costCalculator.Calculate(difficulty, role);

            var usageRecord = new UsageRecord
            {
                UserId = userId,
                Endpoint = originalPath,
                HttpMethod = context.Request.Method,
                Difficulty = difficulty,
                Cost = cost,
                ResponseTimeMs = stopwatch.ElapsedMilliseconds,
                StatusCode = context.Response.StatusCode,
                RoutedToCluster = routedCluster,
                Timestamp = DateTime.UtcNow
            };

            await usageService.RecordUsageAsync(usageRecord);

            // Add cost header for transparency
            context.Response.Headers["X-Request-Cost"] = cost.ToString("F6");
            context.Response.Headers["X-Request-Difficulty"] = difficulty.ToString();

            _logger.LogInformation(
                "Request tracked: {Method} {Path} | User: {UserId} | Difficulty: {Difficulty} | Cost: ${Cost:F6} | Time: {Time}ms",
                context.Request.Method, originalPath, userId, difficulty, cost, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            // Don't fail the request if tracking fails
            _logger.LogError(ex, "Failed to track usage for request {Path}", originalPath);
        }
    }

    private static string? GetUserId(HttpContext context)
    {
        return context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? context.User.FindFirst(ClaimTypes.Name)?.Value;
    }
}

/// <summary>
/// Extension methods for cost tracking middleware
/// </summary>
public static class CostTrackingMiddlewareExtensions
{
    public static IApplicationBuilder UseCostTracking(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CostTrackingMiddleware>();
    }
}
