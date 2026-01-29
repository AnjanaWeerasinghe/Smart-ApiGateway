using Microsoft.EntityFrameworkCore;
using ApiGateway.Data;
using ApiGateway.Models;
using ApiGateway.Models.DTOs;

namespace ApiGateway.Services;

/// <summary>
/// Service for tracking and querying user API usage
/// </summary>
public interface IUsageService
{
    Task RecordUsageAsync(UsageRecord record);
    Task<UsageSummaryDto> GetUsageSummaryAsync(string userId);
    Task<PaginatedResponse<UsageRecordDto>> GetUsageHistoryAsync(string userId, int page = 1, int pageSize = 20);
    Task<decimal> GetMonthlySpendAsync(string userId);
    Task<bool> HasBudgetRemainingAsync(string userId, decimal requiredAmount);
    Task<IEnumerable<UsageRecordDto>> GetRecentUsageAsync(string userId, int count = 10);
}

public class UsageService : IUsageService
{
    private readonly AppDbContext _context;
    private readonly ILogger<UsageService> _logger;

    public UsageService(AppDbContext context, ILogger<UsageService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Record a new usage entry
    /// </summary>
    public async Task RecordUsageAsync(UsageRecord record)
    {
        try
        {
            record.Timestamp = DateTime.UtcNow;
            _context.UsageRecords.Add(record);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to record usage for user {UserId}", record.UserId);
            throw;
        }
    }

    /// <summary>
    /// Get comprehensive usage summary for a user
    /// </summary>
    public async Task<UsageSummaryDto> GetUsageSummaryAsync(string userId)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var startOfDay = DateTime.UtcNow.Date;

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == userId || u.Id.ToString() == userId);

        var monthlyRecords = await _context.UsageRecords
            .Where(r => r.UserId == userId && r.Timestamp >= startOfMonth)
            .ToListAsync();

        var todayRecords = monthlyRecords
            .Where(r => r.Timestamp >= startOfDay)
            .ToList();

        var totalCost = monthlyRecords.Sum(r => r.Cost);
        var monthlyBudget = user?.MonthlyBudget ?? 10.00m;

        return new UsageSummaryDto
        {
            UserId = userId,
            TotalCostThisMonth = totalCost,
            MonthlyBudget = monthlyBudget,
            RemainingBudget = Math.Max(0, monthlyBudget - totalCost),
            TotalRequestsThisMonth = monthlyRecords.Count,
            RequestsToday = todayRecords.Count,
            AverageDifficulty = monthlyRecords.Count > 0 
                ? monthlyRecords.Average(r => r.Difficulty) 
                : 0,
            AverageResponseTimeMs = monthlyRecords.Count > 0 
                ? monthlyRecords.Average(r => r.ResponseTimeMs) 
                : 0
        };
    }

    /// <summary>
    /// Get paginated usage history
    /// </summary>
    public async Task<PaginatedResponse<UsageRecordDto>> GetUsageHistoryAsync(
        string userId, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.UsageRecords
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Timestamp);

        var totalCount = await query.CountAsync();
        
        var records = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new UsageRecordDto
            {
                Id = r.Id,
                Endpoint = r.Endpoint,
                HttpMethod = r.HttpMethod,
                Difficulty = r.Difficulty,
                Cost = r.Cost,
                ResponseTimeMs = r.ResponseTimeMs,
                StatusCode = r.StatusCode,
                RoutedToCluster = r.RoutedToCluster,
                Timestamp = r.Timestamp
            })
            .ToListAsync();

        return new PaginatedResponse<UsageRecordDto>
        {
            Data = records,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    /// <summary>
    /// Get total spend for current month
    /// </summary>
    public async Task<decimal> GetMonthlySpendAsync(string userId)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        return await _context.UsageRecords
            .Where(r => r.UserId == userId && r.Timestamp >= startOfMonth)
            .SumAsync(r => r.Cost);
    }

    /// <summary>
    /// Check if user has enough budget remaining
    /// </summary>
    public async Task<bool> HasBudgetRemainingAsync(string userId, decimal requiredAmount)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == userId || u.Id.ToString() == userId);

        if (user == null) return false;

        var currentSpend = await GetMonthlySpendAsync(userId);
        return (user.MonthlyBudget - currentSpend) >= requiredAmount;
    }

    /// <summary>
    /// Get recent usage records
    /// </summary>
    public async Task<IEnumerable<UsageRecordDto>> GetRecentUsageAsync(string userId, int count = 10)
    {
        return await _context.UsageRecords
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Timestamp)
            .Take(count)
            .Select(r => new UsageRecordDto
            {
                Id = r.Id,
                Endpoint = r.Endpoint,
                HttpMethod = r.HttpMethod,
                Difficulty = r.Difficulty,
                Cost = r.Cost,
                ResponseTimeMs = r.ResponseTimeMs,
                StatusCode = r.StatusCode,
                RoutedToCluster = r.RoutedToCluster,
                Timestamp = r.Timestamp
            })
            .ToListAsync();
    }
}
