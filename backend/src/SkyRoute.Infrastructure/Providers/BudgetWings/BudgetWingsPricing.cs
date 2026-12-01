using SkyRoute.Domain.Common;

namespace SkyRoute.Infrastructure.Providers.BudgetWings;

public static class BudgetWingsPricing
{
    public const decimal MinimumPerPassenger = 29.99m;

    public static decimal Apply(decimal baseFarePerPassenger)
    {
        var discounted = PriceRounding.Round(baseFarePerPassenger * 0.90m);
        return Math.Max(discounted, MinimumPerPassenger);
    }
}
