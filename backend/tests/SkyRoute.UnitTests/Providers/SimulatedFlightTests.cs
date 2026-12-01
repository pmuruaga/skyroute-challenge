using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Common;
using SkyRoute.Domain.Flights;
using SkyRoute.Infrastructure.Providers;
using SkyRoute.Infrastructure.Providers.BudgetWings;
using SkyRoute.Infrastructure.Providers.GlobalAir;

namespace SkyRoute.UnitTests.Providers;

public class SimulatedFlightTests
{
    private static readonly Airport Eze = new("EZE", "Ministro Pistarini", "Buenos Aires", "AR");
    private static readonly Airport Aep = new("AEP", "Aeroparque Jorge Newbery", "Buenos Aires", "AR");
    private static readonly Airport Cor = new("COR", "Ingeniero Ambrosio Taravella", "Córdoba", "AR");
    private static readonly Airport Gru = new("GRU", "Guarulhos", "São Paulo", "BR");
    private static readonly Airport Mad = new("MAD", "Adolfo Suárez Madrid-Barajas", "Madrid", "ES");

    [Fact]
    public void Business_and_first_base_fares_are_much_higher_than_economy()
    {
        var economy = RoutePlan.BaseFarePerPassenger(Eze, Mad, CabinClass.Economy, 1m, 0m);
        var business = RoutePlan.BaseFarePerPassenger(Eze, Mad, CabinClass.Business, 1m, 0m);
        var first = RoutePlan.BaseFarePerPassenger(Eze, Mad, CabinClass.First, 1m, 0m);

        Assert.Equal(600m, economy);
        Assert.Equal(1500m, business);
        Assert.Equal(2400m, first);
    }

    [Fact]
    public void Domestic_flights_stay_short_and_the_madrid_route_stays_long_haul()
    {
        var domestic = new FlightSearchCriteria(Eze, Aep, new DateOnly(2027, 1, 15), 1, CabinClass.Economy);
        var longHaul = new FlightSearchCriteria(Eze, Mad, new DateOnly(2027, 1, 15), 2, CabinClass.Business);

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var hop = GlobalAirMockData.Create(domestic);
            var toMadrid = BudgetWingsMockData.Create(longHaul);

            Assert.InRange(hop.Count, 3, 5);
            Assert.InRange(toMadrid.Count, 3, 5);
            Assert.All(hop, flight => Assert.InRange((flight.Arrival - flight.Departure).TotalMinutes, 30, 90));
            Assert.All(toMadrid, flight => Assert.InRange((flight.Arrival - flight.Departure).TotalMinutes, 750, 860));
            Assert.All(hop, flight => Assert.StartsWith("GA", flight.FlightNumber));
            Assert.All(toMadrid, flight => Assert.StartsWith("BW", flight.FlightNumber));
        }
    }

    [Fact]
    public void Eze_to_madrid_keeps_the_local_offsets_of_each_airport()
    {
        var (departure, arrival) = RoutePlan.Schedule(Eze, Mad, new DateOnly(2027, 1, 15), new TimeOnly(22, 30), 795);

        Assert.Equal(new DateTimeOffset(2027, 1, 15, 22, 30, 0, TimeSpan.FromHours(-3)), departure);
        Assert.Equal(new DateTimeOffset(2027, 1, 16, 15, 45, 0, TimeSpan.FromHours(1)), arrival);
        Assert.Equal(TimeSpan.FromMinutes(795), arrival - departure);
    }

    [Fact]
    public void Cor_gru_returns_no_flights_from_either_provider()
    {
        var toSaoPaulo = new FlightSearchCriteria(Cor, Gru, new DateOnly(2027, 3, 1), 1, CabinClass.Economy);
        var toCordoba = new FlightSearchCriteria(Gru, Cor, new DateOnly(2027, 3, 1), 1, CabinClass.Economy);

        Assert.Empty(GlobalAirMockData.Create(toSaoPaulo));
        Assert.Empty(BudgetWingsMockData.Create(toSaoPaulo));
        Assert.Empty(GlobalAirMockData.Create(toCordoba));
        Assert.Empty(BudgetWingsMockData.Create(toCordoba));
    }

    [Fact]
    public void Aep_cor_promo_fare_is_floored_at_29_99_per_passenger()
    {
        var criteria = new FlightSearchCriteria(Aep, Cor, new DateOnly(2027, 3, 1), 2, CabinClass.Economy);
        var flights = BudgetWingsMockData.Create(criteria);
        var promo = Assert.Single(flights, flight => flight.FlightNumber == BudgetWingsMockData.PromoFlightNumber);
        var discounted = PriceRounding.Round(promo.BaseFarePerPassenger * 0.90m);

        Assert.True(discounted < BudgetWingsPricing.MinimumPerPassenger);
        Assert.Equal(29.99m, BudgetWingsPricing.Apply(promo.BaseFarePerPassenger));
        Assert.Equal(59.98m, BudgetWingsPricing.Apply(promo.BaseFarePerPassenger) * criteria.Passengers);
    }
}
