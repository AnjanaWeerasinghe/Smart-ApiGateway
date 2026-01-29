using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ApiGateway.Auth;
using ApiGateway.Data;
using ApiGateway.Models;
using ApiGateway.Services;

namespace ApiGateway.Controllers;

/// <summary>
/// Admin controller for system management
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = RbacPolicies.PolicyAdminOnly)]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IRateLimitService _rateLimitService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        AppDbContext context,
        IRateLimitService rateLimitService,
        ILogger<AdminController> logger)
    {
        _context = context;
        _rateLimitService = rateLimitService;
        _logger = logger;
    }

    /// <summary>
    /// Get all users (admin only)
    /// </summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(IEnumerable<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<object>>> GetAllUsers()
    {
        var users = await _context.Users
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.Role,
                u.MonthlyBudget,
                u.RateLimitPerMinute,
                u.IsActive,
                u.CreatedAt,
                u.LastLoginAt
            })
            .ToListAsync();

        return Ok(users);
    }

    /// <summary>
    /// Update user role
    /// </summary>
    [HttpPut("users/{userId}/role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserRole(int userId, [FromBody] UpdateRoleRequest request)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return NotFound(new { error = "User not found" });
        }

        var validRoles = new[] { RbacPolicies.RoleFree, RbacPolicies.RolePremium, 
                                  RbacPolicies.RoleEnterprise, RbacPolicies.RoleAdmin };
        
        if (!validRoles.Contains(request.Role))
        {
            return BadRequest(new { error = "Invalid role", validRoles });
        }

        user.Role = request.Role;
        
        // Adjust budget and rate limit based on role
        user.MonthlyBudget = request.Role switch
        {
            RbacPolicies.RoleFree => 10.00m,
            RbacPolicies.RolePremium => 100.00m,
            RbacPolicies.RoleEnterprise => 1000.00m,
            RbacPolicies.RoleAdmin => 10000.00m,
            _ => 10.00m
        };

        user.RateLimitPerMinute = request.Role switch
        {
            RbacPolicies.RoleFree => 60,
            RbacPolicies.RolePremium => 300,
            RbacPolicies.RoleEnterprise => 1200,
            RbacPolicies.RoleAdmin => 6000,
            _ => 60
        };

        await _context.SaveChangesAsync();

        _logger.LogInformation("User {UserId} role updated to {Role} by admin", userId, request.Role);

        return Ok(new 
        { 
            message = "Role updated successfully",
            userId,
            newRole = user.Role,
            newBudget = user.MonthlyBudget,
            newRateLimit = user.RateLimitPerMinute
        });
    }

    /// <summary>
    /// Reset rate limit for a user
    /// </summary>
    [HttpPost("users/{username}/reset-rate-limit")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetRateLimit(string username)
    {
        await _rateLimitService.ResetRateLimitAsync(username);
        
        _logger.LogInformation("Rate limit reset for user {Username} by admin", username);
        
        return Ok(new { message = $"Rate limit reset for user {username}" });
    }

    /// <summary>
    /// Get system statistics
    /// </summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<ActionResult<object>> GetSystemStats()
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var startOfDay = DateTime.UtcNow.Date;

        var stats = new
        {
            users = new
            {
                total = await _context.Users.CountAsync(),
                active = await _context.Users.CountAsync(u => u.IsActive),
                byRole = await _context.Users
                    .GroupBy(u => u.Role)
                    .Select(g => new { role = g.Key, count = g.Count() })
                    .ToListAsync()
            },
            usage = new
            {
                totalRequestsThisMonth = await _context.UsageRecords
                    .CountAsync(r => r.Timestamp >= startOfMonth),
                totalRequestsToday = await _context.UsageRecords
                    .CountAsync(r => r.Timestamp >= startOfDay),
                totalCostThisMonth = await _context.UsageRecords
                    .Where(r => r.Timestamp >= startOfMonth)
                    .SumAsync(r => r.Cost),
                averageDifficulty = await _context.UsageRecords
                    .Where(r => r.Timestamp >= startOfMonth)
                    .AverageAsync(r => (double?)r.Difficulty) ?? 0
            },
            timestamp = DateTime.UtcNow
        };

        return Ok(stats);
    }

    /// <summary>
    /// Deactivate a user
    /// </summary>
    [HttpPost("users/{userId}/deactivate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateUser(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return NotFound(new { error = "User not found" });
        }

        user.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("User {UserId} deactivated by admin", userId);

        return Ok(new { message = $"User {user.Username} deactivated" });
    }
}

public class UpdateRoleRequest
{
    public string Role { get; set; } = string.Empty;
}
