using System.Security.Claims;
using ApiGateway.Services;

namespace ApiGateway.Middleware;

/// <summary>
/// Middleware for checking user budget before processing expensive requests
/// </summary>
public class BudgetCheckMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<BudgetCheckMiddleware> _logger;

    public BudgetCheckMiddleware(RequestDelegate next, ILogger<BudgetCheckMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context, 
        IUsageService usageService,
        ICostCalculator costCalculator)
    {
        // Skip for non-billable paths
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        if (path.Contains("/health") || path.Contains("/swagger") || 
            path.Contains("/auth") || path.Contains("/api/usage"))
        {
            await _next(context);
            return;
        }

        var userId = context.User.FindFirst(ClaimTypes.Name)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            await _next(context);
            return;
        }

        // Get estimated cost for this request
        var difficulty = context.Items.TryGetValue("RequestDifficulty", out var diff) 
            ? (int)diff! 
            : 3;
        var role = context.User.FindFirst(ClaimTypes.Role)?.Value ?? "Free";
        var estimatedCost = costCalculator.Calculate(difficulty, role);

        // Check if user has budget remaining
        var hasBudget = await usageService.HasBudgetRemainingAsync(userId, estimatedCost);
        
        if (!hasBudget)
        {
            var summary = await usageService.GetUsageSummaryAsync(userId);
            
            _logger.LogWarning(
                "User {UserId} exceeded budget. Monthly spend: ${Spend:F4}, Budget: ${Budget:F4}",
                userId, summary.TotalCostThisMonth, summary.MonthlyBudget);

            context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Budget exceeded",
                message = "You have exceeded your monthly budget. Please upgrade your plan or wait until next month.",
                monthlyBudget = summary.MonthlyBudget,
                currentSpend = summary.TotalCostThisMonth,
                estimatedCost = estimatedCost,
                upgrade = "Visit /api/upgrade to increase your budget limit."
            });
            return;
        }

        await _next(context);
    }
}

/// <summary>
/// Extension methods for budget check middleware
/// </summary>
public static class BudgetCheckMiddlewareExtensions
{
    public static IApplicationBuilder UseBudgetCheck(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<BudgetCheckMiddleware>();
    }
}
