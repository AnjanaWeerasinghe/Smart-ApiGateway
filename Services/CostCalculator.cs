using ApiGateway.Auth;

namespace ApiGateway.Services;

/// <summary>
/// Service for calculating request costs based on difficulty and user tier
/// </summary>
public interface ICostCalculator
{
    decimal Calculate(int difficulty, string userRole = "Free");
    decimal GetBaseRate(int difficulty);
    decimal ApplyDiscount(decimal cost, string userRole);
}

public class CostCalculator : ICostCalculator
{
    // Base rate per difficulty point (in dollars)
    private const decimal BaseRatePerPoint = 0.001m;

    // Difficulty multipliers for non-linear scaling
    private static readonly Dictionary<int, decimal> DifficultyMultipliers = new()
    {
        { 1, 0.5m },
        { 2, 0.75m },
        { 3, 1.0m },
        { 4, 1.5m },
        { 5, 2.0m },
        { 6, 3.0m },
        { 7, 5.0m },
        { 8, 8.0m },
        { 9, 12.0m },
        { 10, 20.0m }
    };

    /// <summary>
    /// Calculate the total cost for a request
    /// </summary>
    public decimal Calculate(int difficulty, string userRole = "Free")
    {
        var baseCost = GetBaseRate(difficulty);
        var finalCost = ApplyDiscount(baseCost, userRole);
        return Math.Round(finalCost, 6);
    }

    /// <summary>
    /// Get the base rate for a difficulty level
    /// </summary>
    public decimal GetBaseRate(int difficulty)
    {
        var clampedDifficulty = Math.Clamp(difficulty, 1, 10);
        var multiplier = DifficultyMultipliers.GetValueOrDefault(clampedDifficulty, 1.0m);
        return BaseRatePerPoint * clampedDifficulty * multiplier;
    }

    /// <summary>
    /// Apply role-based discount
    /// </summary>
    public decimal ApplyDiscount(decimal cost, string userRole)
    {
        var discount = RbacPolicies.GetCostDiscount(userRole);
        return cost * (1 - discount);
    }
}
