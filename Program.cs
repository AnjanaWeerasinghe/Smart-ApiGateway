using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;
using ApiGateway.Auth;
using ApiGateway.Data;
using ApiGateway.Middleware;
using ApiGateway.Services;

var builder = WebApplication.CreateBuilder(args);

// ========================================
// 1. DATABASE CONFIGURATION
// ========================================
// Using InMemory database for development/testing
// Switch to SQL Server in production by uncommenting below
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseInMemoryDatabase("ApiGatewayDb");
    // For SQL Server production:
    // var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    // options.UseSqlServer(connectionString);
});

// ========================================
// 2. REDIS CONFIGURATION
// ========================================
var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
try
{
    var redis = ConnectionMultiplexer.Connect(redisConnectionString);
    builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
}
catch (Exception ex)
{
    // Log warning but don't fail - rate limiting will fail open
    Console.WriteLine($"Warning: Redis connection failed - {ex.Message}. Rate limiting will be disabled.");
    builder.Services.AddSingleton<IConnectionMultiplexer>(
        ConnectionMultiplexer.Connect("localhost:6379,abortConnect=false"));
}

// ========================================
// 3. JWT AUTHENTICATION
// ========================================
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                if (context.Exception is SecurityTokenExpiredException)
                {
                    context.Response.Headers.Append("Token-Expired", "true");
                }
                return Task.CompletedTask;
            }
        };
    });

// ========================================
// 4. AUTHORIZATION (RBAC)
// ========================================
builder.Services.AddAuthorization(options =>
{
    RbacPolicies.ConfigurePolicies(options);
});

// ========================================
// 5. APPLICATION SERVICES
// ========================================
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<IDifficultyScorer, DifficultyScorer>();
builder.Services.AddScoped<ICostCalculator, CostCalculator>();
builder.Services.AddScoped<IUsageService, UsageService>();
builder.Services.AddScoped<IRateLimitService, RateLimitService>();

// ========================================
// 6. YARP REVERSE PROXY
// ========================================
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// ========================================
// 7. CONTROLLERS & SWAGGER
// ========================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Intelligent API Gateway",
        Version = "v1",
        Description = "An intelligent .NET API Gateway with YARP routing, JWT authentication, " +
                      "RBAC, rate limiting, difficulty scoring, and cost tracking.",
        Contact = new OpenApiContact
        {
            Name = "API Gateway Team",
            Email = "api@gateway.local"
        }
    });

    // Add JWT authentication to Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. " +
                      "Enter 'Bearer' [space] and then your token in the text input below.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ========================================
// 8. CORS
// ========================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders(
                  "X-RateLimit-Limit",
                  "X-RateLimit-Remaining",
                  "X-RateLimit-Reset",
                  "X-Request-Cost",
                  "X-Request-Difficulty");
    });
});

var app = builder.Build();

// ========================================
// MIDDLEWARE PIPELINE
// ========================================

// 1. Global exception handling (first in pipeline)
app.UseGlobalExceptionHandling();

// 2. CORS
app.UseCors("AllowAll");

// 3. Swagger (development only)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Gateway v1");
        options.RoutePrefix = "swagger";
    });
}

// 4. HTTPS redirection
app.UseHttpsRedirection();

// 5. Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// 6. Rate limiting (after auth so we know who the user is)
app.UseRateLimiting();

// 7. Difficulty scoring (determines routing)
app.UseDifficultyScoring();

// 8. Budget check (before expensive operations)
app.UseBudgetCheck();

// 9. Cost tracking (tracks after request completes)
app.UseCostTracking();

// 10. Map controllers
app.MapControllers();

// 11. YARP reverse proxy (for backend services)
app.MapReverseProxy();

// ========================================
// DATABASE INITIALIZATION
// ========================================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        // Ensure database is created (for development)
        db.Database.EnsureCreated();
        Console.WriteLine("✅ Database initialized successfully");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ Database initialization warning: {ex.Message}");
    }
}

Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════════╗
║           🚪 Intelligent API Gateway Started                     ║
╠══════════════════════════════════════════════════════════════════╣
║  🌐 Swagger UI: https://localhost:5001/swagger                   ║
║  🏥 Health:     https://localhost:5001/health                    ║
║  🔐 Auth:       https://localhost:5001/api/auth/login            ║
║  📊 Usage:      https://localhost:5001/api/usage/summary         ║
╚══════════════════════════════════════════════════════════════════╝
");

app.Run();
