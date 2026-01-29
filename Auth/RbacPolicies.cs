using Microsoft.AspNetCore.Authorization;

namespace ApiGateway.Auth;

/// <summary>
/// Role-Based Access Control (RBAC) policies configuration
/// </summary>
public static class RbacPolicies
{
    // Role names
    public const string RoleFree = "Free";
    public const string RolePremium = "Premium";
    public const string RoleEnterprise = "Enterprise";
    public const string RoleAdmin = "Admin";

    // Policy names
    public const string PolicyFreeOrAbove = "FreeOrAbove";
    public const string PolicyPremiumOrAbove = "PremiumOrAbove";
    public const string PolicyEnterpriseOrAbove = "EnterpriseOrAbove";
    public const string PolicyAdminOnly = "AdminOnly";
    public const string PolicyCanAccessComplexRoutes = "CanAccessComplexRoutes";
    public const string PolicyCanAccessPremiumFeatures = "CanAccessPremiumFeatures";

    /// <summary>
    /// Configure all RBAC policies
    /// </summary>
    public static void ConfigurePolicies(AuthorizationOptions options)
    {
        // Basic tier policies - hierarchical
        options.AddPolicy(PolicyFreeOrAbove, policy =>
            policy.RequireRole(RoleFree, RolePremium, RoleEnterprise, RoleAdmin));

        options.AddPolicy(PolicyPremiumOrAbove, policy =>
            policy.RequireRole(RolePremium, RoleEnterprise, RoleAdmin));

        options.AddPolicy(PolicyEnterpriseOrAbove, policy =>
            policy.RequireRole(RoleEnterprise, RoleAdmin));

        options.AddPolicy(PolicyAdminOnly, policy =>
            policy.RequireRole(RoleAdmin));

        // Feature-based policies
        options.AddPolicy(PolicyCanAccessComplexRoutes, policy =>
            policy.RequireRole(RolePremium, RoleEnterprise, RoleAdmin)
                  .RequireAuthenticatedUser());

        options.AddPolicy(PolicyCanAccessPremiumFeatures, policy =>
            policy.RequireRole(RolePremium, RoleEnterprise, RoleAdmin)
                  .RequireClaim("monthly_budget"));
    }

    /// <summary>
    /// Get the rate limit multiplier based on user role
    /// </summary>
    public static int GetRateLimitMultiplier(string role)
    {
        return role switch
        {
            RoleFree => 1,        // 60 requests/min
            RolePremium => 5,     // 300 requests/min
            RoleEnterprise => 20, // 1200 requests/min
            RoleAdmin => 100,     // 6000 requests/min
            _ => 1
        };
    }

    /// <summary>
    /// Get the cost discount based on user role
    /// </summary>
    public static decimal GetCostDiscount(string role)
    {
        return role switch
        {
            RoleFree => 0m,
            RolePremium => 0.10m,     // 10% discount
            RoleEnterprise => 0.25m,  // 25% discount
            RoleAdmin => 1.0m,        // Free (100% discount)
            _ => 0m
        };
    }

    /// <summary>
    /// Check if a role can access a given difficulty level
    /// </summary>
    public static bool CanAccessDifficulty(string role, int difficulty)
    {
        return role switch
        {
            RoleFree => difficulty <= 3,
            RolePremium => difficulty <= 7,
            RoleEnterprise => true,
            RoleAdmin => true,
            _ => difficulty <= 3
        };
    }

    /// <summary>
    /// Get the maximum allowed difficulty for a role
    /// </summary>
    public static int GetMaxDifficulty(string role)
    {
        return role switch
        {
            RoleFree => 3,
            RolePremium => 7,
            RoleEnterprise => 10,
            RoleAdmin => 10,
            _ => 3
        };
    }
}
