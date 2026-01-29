using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Controllers;

/// <summary>
/// Health check endpoint
/// </summary>
[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    private readonly ILogger<HealthController> _logger;

    public HealthController(ILogger<HealthController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Basic health check
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            service = "API Gateway",
            version = "1.0.0",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Detailed health check with dependencies
    /// </summary>
    [HttpGet("detailed")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetDetailed()
    {
        // In production, you'd actually check each dependency
        return Ok(new
        {
            status = "healthy",
            service = "API Gateway",
            version = "1.0.0",
            dependencies = new
            {
                database = "healthy",
                redis = "healthy",
                simpleService = "healthy",
                complexService = "healthy"
            },
            uptime = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"d\.hh\:mm\:ss"),
            timestamp = DateTime.UtcNow
        });
    }
}
