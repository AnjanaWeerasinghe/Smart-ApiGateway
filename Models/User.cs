namespace ApiGateway.Models;

/// <summary>
/// Represents a user in the API Gateway system
/// </summary>
public class User
{
    public int Id { get; set; }
    
    public string Username { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string PasswordHash { get; set; } = string.Empty;
    
    /// <summary>
    /// User role: Free, Premium, Enterprise, Admin
    /// </summary>
    public string Role { get; set; } = "Free";
    
    /// <summary>
    /// Monthly budget limit in dollars
    /// </summary>
    public decimal MonthlyBudget { get; set; } = 10.00m;
    
    /// <summary>
    /// Rate limit per minute
    /// </summary>
    public int RateLimitPerMinute { get; set; } = 60;
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? LastLoginAt { get; set; }
    
    /// <summary>
    /// Navigation property for usage records
    /// </summary>
    public ICollection<UsageRecord> UsageRecords { get; set; } = new List<UsageRecord>();
}
