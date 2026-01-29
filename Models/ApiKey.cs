namespace ApiGateway.Models;

/// <summary>
/// API Key for service-to-service authentication
/// </summary>
public class ApiKey
{
    public int Id { get; set; }
    
    public string Key { get; set; } = string.Empty;
    
    public string Name { get; set; } = string.Empty;
    
    public string UserId { get; set; } = string.Empty;
    
    /// <summary>
    /// Scopes this API key has access to
    /// </summary>
    public string Scopes { get; set; } = "read";
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? ExpiresAt { get; set; }
    
    public DateTime? LastUsedAt { get; set; }
}
