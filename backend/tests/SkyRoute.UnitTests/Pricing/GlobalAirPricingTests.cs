using SkyRoute.Infrastructure.Providers.GlobalAir;

namespace SkyRoute.UnitTests.Pricing;

public class GlobalAirPricingTests
{
    public static TheoryData<decimal, decimal> PerPassengerFares { get; } = new()
    {
        { 200.00m, 230.00m },
        { 99.99m, 114.99m }
    };

    [Theory]
    [MemberData(nameof(PerPassengerFares))]
    public void Apply_adds_fifteen_percent_and_rounds_to_two_decimals(decimal baseFare, decimal expected)
    {
        Assert.Equal(expected, GlobalAirPricing.Apply(baseFare));
    }

    [Fact]
    public void Half_cent_is_rounded_up_before_multiplying_by_passengers()
    {
        var perPassenger = GlobalAirPricing.Apply(10.30m);

        Assert.Equal(11.85m, perPassenger);
        Assert.Equal(35.55m, perPassenger * 3);
    }

    [Fact]
    public void Three_passengers_pay_three_times_the_rounded_fare()
    {
        var perPassenger = GlobalAirPricing.Apply(99.99m);

        Assert.Equal(114.99m, perPassenger);
        Assert.Equal(344.97m, perPassenger * 3);
    }
}
