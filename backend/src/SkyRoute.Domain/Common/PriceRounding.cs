namespace SkyRoute.Domain.Common;

public static class PriceRounding
{
    public static decimal Round(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
