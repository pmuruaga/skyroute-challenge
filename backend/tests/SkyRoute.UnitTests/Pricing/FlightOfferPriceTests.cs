using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Flights;

namespace SkyRoute.UnitTests.Pricing;

public class FlightOfferPriceTests
{
    [Fact]
    public void Total_is_the_rounded_per_passenger_fare_times_the_passenger_count()
    {
        var halfUp = Offer(11.85m, 3);
        var floor = Offer(29.99m, 3);

        Assert.Equal(35.55m, halfUp.TotalPrice);
        Assert.Equal(89.97m, floor.TotalPrice);
        Assert.Equal(TimeSpan.FromMinutes(795), halfUp.Duration);
    }

    private static FlightOffer Offer(decimal pricePerPassenger, int passengers)
    {
        var departure = new DateTimeOffset(2027, 1, 15, 22, 30, 0, TimeSpan.FromHours(-3));
        return new FlightOffer(
            Guid.NewGuid(),
            "GlobalAir",
            "GA1402",
            new Airport("EZE", "Ministro Pistarini", "Buenos Aires", "AR"),
            new Airport("MAD", "Adolfo Suárez Madrid-Barajas", "Madrid", "ES"),
            departure,
            departure.AddMinutes(795),
            CabinClass.Economy,
            passengers,
            pricePerPassenger,
            "USD");
    }
}
