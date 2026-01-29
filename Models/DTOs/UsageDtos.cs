namespace ApiGateway.Models.DTOs;

/// <summary>
/// User usage summary
/// </summary>
public class UsageSummaryDto
{
    public string UserId { get; set; } = string.Empty;
    public decimal TotalCostThisMonth { get; set; }
    public decimal MonthlyBudget { get; set; }
    public decimal RemainingBudget { get; set; }
    public int TotalRequestsThisMonth { get; set; }
    public int RequestsToday { get; set; }
    public double AverageDifficulty { get; set; }
    public double AverageResponseTimeMs { get; set; }
}

/// <summary>
/// Detailed usage record for API response
/// </summary>
public class UsageRecordDto
{
    public int Id { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public int Difficulty { get; set; }
    public decimal Cost { get; set; }
    public long ResponseTimeMs { get; set; }
    public int StatusCode { get; set; }
    public string RoutedToCluster { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Paginated response wrapper
/// </summary>
public class PaginatedResponse<T>
{
    public IEnumerable<T> Data { get; set; } = Enumerable.Empty<T>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
