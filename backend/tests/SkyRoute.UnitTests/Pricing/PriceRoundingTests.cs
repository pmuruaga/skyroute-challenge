using SkyRoute.Domain.Common;

namespace SkyRoute.UnitTests.Pricing;

public class PriceRoundingTests
{
    [Fact]
    public void Round_sends_an_exact_half_cent_away_from_zero()
    {
        Assert.Equal(11.84m, Math.Round(11.845m, 2, MidpointRounding.ToEven));
        Assert.Equal(11.85m, PriceRounding.Round(11.845m));
    }

    [Fact]
    public void Round_keeps_an_already_rounded_amount()
    {
        Assert.Equal(230.00m, PriceRounding.Round(230.00m));
        Assert.Equal(29.99m, PriceRounding.Round(29.99m));
    }
}
