using System.Security.Claims;
using ApiGateway.Auth;
using ApiGateway.Services;

namespace ApiGateway.Middleware;

/// <summary>
/// Middleware for scoring request difficulty and routing to appropriate backend
/// </summary>
public class DifficultyScoringMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DifficultyScoringMiddleware> _logger;

    public DifficultyScoringMiddleware(RequestDelegate next, ILogger<DifficultyScoringMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IDifficultyScorer difficultyScorer)
    {
        // Skip for non-proxied paths
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        if (path.Contains("/health") || path.Contains("/swagger") || 
            path.Contains("/auth") || path.Contains("/api/usage") ||
            path.Contains("/api/admin"))
        {
            await _next(context);
            return;
        }

        // Calculate difficulty score
        var difficulty = difficultyScorer.Score(context);
        context.Items["RequestDifficulty"] = difficulty;

        // Check if user role allows this difficulty level
        var role = context.User.FindFirst(ClaimTypes.Role)?.Value ?? "Free";
        if (!RbacPolicies.CanAccessDifficulty(role, difficulty))
        {
            var maxAllowed = RbacPolicies.GetMaxDifficulty(role);
            _logger.LogWarning(
                "User {User} with role {Role} attempted difficulty {Difficulty} (max allowed: {MaxAllowed})",
                context.User.Identity?.Name, role, difficulty, maxAllowed);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Access denied",
                message = $"Your {role} tier allows difficulty up to {maxAllowed}. This request has difficulty {difficulty}.",
                difficulty = difficulty,
                maxAllowedDifficulty = maxAllowed,
                upgrade = "Consider upgrading to Premium or Enterprise for higher difficulty requests."
            });
            return;
        }

        // Route based on difficulty
        var (cluster, newPathPrefix) = GetRoutingDestination(difficulty);
        context.Items["RoutedCluster"] = cluster;

        // Modify path for YARP routing (prepend routing prefix)
        if (!path.StartsWith("/simple") && !path.StartsWith("/complex") && !path.StartsWith("/premium"))
        {
            var originalPath = context.Request.Path;
            context.Request.Path = new PathString(newPathPrefix + originalPath);
            
            _logger.LogDebug(
                "Request routed: {OriginalPath} -> {NewPath} (Difficulty: {Difficulty}, Cluster: {Cluster})",
                originalPath, context.Request.Path, difficulty, cluster);
        }

        await _next(context);
    }

    /// <summary>
    /// Determine routing destination based on difficulty
    /// </summary>
    private static (string cluster, string pathPrefix) GetRoutingDestination(int difficulty)
    {
        return difficulty switch
        {
            <= 3 => ("simple-cluster", "/simple"),
            <= 6 => ("medium-cluster", "/medium"),
            _ => ("complex-cluster", "/complex")
        };
    }
}

/// <summary>
/// Extension methods for difficulty scoring middleware
/// </summary>
public static class DifficultyScoringMiddlewareExtensions
{
    public static IApplicationBuilder UseDifficultyScoring(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<DifficultyScoringMiddleware>();
    }
}
