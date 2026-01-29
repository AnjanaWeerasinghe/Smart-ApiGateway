namespace ApiGateway.Models;

/// <summary>
/// Tracks API usage and cost per request
/// </summary>
public class UsageRecord
{
    public int Id { get; set; }
    
    public string UserId { get; set; } = string.Empty;
    
    /// <summary>
    /// The endpoint that was called
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;
    
    /// <summary>
    /// HTTP method used
    /// </summary>
    public string HttpMethod { get; set; } = string.Empty;
    
    /// <summary>
    /// Difficulty score (1-10)
    /// </summary>
    public int Difficulty { get; set; }
    
    /// <summary>
    /// Cost in dollars for this request
    /// </summary>
    public decimal Cost { get; set; }
    
    /// <summary>
    /// Response time in milliseconds
    /// </summary>
    public long ResponseTimeMs { get; set; }
    
    /// <summary>
    /// HTTP status code returned
    /// </summary>
    public int StatusCode { get; set; }
    
    /// <summary>
    /// Which cluster handled the request
    /// </summary>
    public string RoutedToCluster { get; set; } = string.Empty;
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Navigation property
    /// </summary>
    public User? User { get; set; }
}
