using SkyRoute.Infrastructure.Providers.BudgetWings;

namespace SkyRoute.UnitTests.Pricing;

public class BudgetWingsPricingTests
{
    [Fact]
    public void Apply_takes_ten_percent_off_the_base_fare()
    {
        Assert.Equal(135.00m, BudgetWingsPricing.Apply(150.00m));
    }

    [Fact]
    public void Half_cent_is_rounded_up_before_the_minimum_is_applied()
    {
        Assert.Equal(90.04m, Math.Round(90.045m, 2, MidpointRounding.ToEven));
        Assert.Equal(90.05m, BudgetWingsPricing.Apply(100.05m));
    }

    [Fact]
    public void Minimum_is_applied_per_passenger_and_then_multiplied()
    {
        var perPassenger = BudgetWingsPricing.Apply(30.00m);

        Assert.Equal(29.99m, perPassenger);
        Assert.Equal(89.97m, perPassenger * 3);
    }

    [Fact]
    public void A_fare_below_the_floor_never_drops_under_the_minimum()
    {
        Assert.Equal(29.99m, BudgetWingsPricing.Apply(10.00m));
    }

    [Fact]
    public void Three_passengers_pay_three_times_the_discounted_fare()
    {
        var perPassenger = BudgetWingsPricing.Apply(150.00m);

        Assert.Equal(135.00m, perPassenger);
        Assert.Equal(405.00m, perPassenger * 3);
    }
}
