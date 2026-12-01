using SkyRoute.Domain.Common;

namespace SkyRoute.Infrastructure.Providers.GlobalAir;

public static class GlobalAirPricing
{
    public static decimal Apply(decimal baseFarePerPassenger) =>
        PriceRounding.Round(baseFarePerPassenger * 1.15m);
}
