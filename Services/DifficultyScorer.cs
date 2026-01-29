namespace ApiGateway.Services;

/// <summary>
/// Service for scoring request difficulty based on path, method, and payload
/// </summary>
public interface IDifficultyScorer
{
    int Score(HttpContext context);
    int ScoreByPath(string path);
    int ScoreByMethod(string method);
    int ScoreByPayloadSize(long contentLength);
}

public class DifficultyScorer : IDifficultyScorer
{
    // Path patterns and their difficulty scores
    private static readonly Dictionary<string, int> PathPatterns = new(StringComparer.OrdinalIgnoreCase)
    {
        // Simple operations (1-3)
        { "health", 1 },
        { "ping", 1 },
        { "status", 1 },
        { "hello", 1 },
        { "simple", 1 },
        { "summary", 2 },
        { "list", 2 },
        { "get", 2 },
        { "info", 2 },
        { "echo", 2 },
        { "metadata", 3 },
        
        // Medium operations (4-6)
        { "medium", 4 },
        { "search", 4 },
        { "filter", 4 },
        { "query", 5 },
        { "analysis", 5 },
        { "report", 5 },
        { "aggregate", 6 },
        { "transform", 6 },
        
        // Complex operations (7-8)
        { "complex", 7 },
        { "predict", 7 },
        { "recommend", 7 },
        { "classify", 7 },
        { "process", 8 },
        { "batch", 8 },
        
        // Very complex operations (9-10)
        { "train", 10 },
        { "finetune", 10 },
        { "generate", 9 },
        { "embed", 9 },
        { "optimize", 9 }
    };

    /// <summary>
    /// Calculate overall difficulty score for a request
    /// </summary>
    public int Score(HttpContext context)
    {
        var pathScore = ScoreByPath(context.Request.Path.Value ?? "");
        var methodScore = ScoreByMethod(context.Request.Method);
        var payloadScore = ScoreByPayloadSize(context.Request.ContentLength ?? 0);

        // Weighted average: path is most important
        var totalScore = (int)Math.Ceiling(
            pathScore * 0.6 +
            methodScore * 0.2 +
            payloadScore * 0.2
        );

        return Math.Clamp(totalScore, 1, 10);
    }

    /// <summary>
    /// Score based on URL path patterns
    /// </summary>
    public int ScoreByPath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return 3; // Default

        var normalizedPath = path.ToLowerInvariant();

        foreach (var pattern in PathPatterns)
        {
            if (normalizedPath.Contains(pattern.Key))
            {
                return pattern.Value;
            }
        }

        // Check path depth - deeper paths tend to be more complex
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return Math.Min(3 + segments.Length, 10);
    }

    /// <summary>
    /// Score based on HTTP method
    /// </summary>
    public int ScoreByMethod(string method)
    {
        return method.ToUpperInvariant() switch
        {
            "GET" => 1,
            "HEAD" => 1,
            "OPTIONS" => 1,
            "DELETE" => 3,
            "PUT" => 4,
            "PATCH" => 4,
            "POST" => 5,
            _ => 3
        };
    }

    /// <summary>
    /// Score based on payload size
    /// </summary>
    public int ScoreByPayloadSize(long contentLength)
    {
        return contentLength switch
        {
            0 => 1,
            < 1024 => 2,           // < 1KB
            < 10240 => 3,          // < 10KB
            < 102400 => 5,         // < 100KB
            < 1048576 => 7,        // < 1MB
            < 10485760 => 9,       // < 10MB
            _ => 10                // >= 10MB
        };
    }
}
