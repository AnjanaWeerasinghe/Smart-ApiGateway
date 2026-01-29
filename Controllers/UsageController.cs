using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ApiGateway.Models.DTOs;
using ApiGateway.Services;

namespace ApiGateway.Controllers;

/// <summary>
/// Controller for accessing usage data and statistics
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsageController : ControllerBase
{
    private readonly IUsageService _usageService;
    private readonly ILogger<UsageController> _logger;

    public UsageController(IUsageService usageService, ILogger<UsageController> logger)
    {
        _usageService = usageService;
        _logger = logger;
    }

    /// <summary>
    /// Get usage summary for the current user
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(UsageSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UsageSummaryDto>> GetUsageSummary()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var summary = await _usageService.GetUsageSummaryAsync(userId);
        return Ok(summary);
    }

    /// <summary>
    /// Get paginated usage history for the current user
    /// </summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(PaginatedResponse<UsageRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResponse<UsageRecordDto>>> GetUsageHistory(
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var history = await _usageService.GetUsageHistoryAsync(userId, page, pageSize);
        return Ok(history);
    }

    /// <summary>
    /// Get recent usage records
    /// </summary>
    [HttpGet("recent")]
    [ProducesResponseType(typeof(IEnumerable<UsageRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UsageRecordDto>>> GetRecentUsage([FromQuery] int count = 10)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        count = Math.Clamp(count, 1, 50);
        var recent = await _usageService.GetRecentUsageAsync(userId, count);
        return Ok(recent);
    }

    /// <summary>
    /// Get current monthly spend
    /// </summary>
    [HttpGet("spend")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<ActionResult<object>> GetMonthlySpend()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var spend = await _usageService.GetMonthlySpendAsync(userId);
        return Ok(new 
        { 
            userId, 
            monthlySpend = spend,
            month = DateTime.UtcNow.ToString("MMMM yyyy")
        });
    }

    private string? GetUserId()
    {
        return User.FindFirst(ClaimTypes.Name)?.Value 
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
