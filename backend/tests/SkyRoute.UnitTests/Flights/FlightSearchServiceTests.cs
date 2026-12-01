using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Flights;
using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Flights;

namespace SkyRoute.UnitTests.Flights;

public class FlightSearchServiceTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Search_for_today_drops_departures_before_now_and_keeps_later_ones()
    {
        var earlier = Offer(Now.AddHours(-3));
        var later = Offer(Now.AddHours(3));
        var service = Service(earlier, later);

        var results = await service.SearchAsync(Criteria(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);

        Assert.Equal([later.OfferId], results.Select(offer => offer.OfferId));
    }

    [Fact]
    public async Task Search_for_tomorrow_keeps_every_flight()
    {
        var morning = Offer(Now.AddDays(1).AddHours(-5));
        var night = Offer(Now.AddDays(1).AddHours(8));
        var service = Service(morning, night);

        var results = await service.SearchAsync(Criteria(DateOnly.FromDateTime(Now.DateTime).AddDays(1)), CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, offer => offer.OfferId == morning.OfferId);
        Assert.Contains(results, offer => offer.OfferId == night.OfferId);
    }

    private static FlightSearchService Service(params FlightOffer[] offers) =>
        new(new IFlightProvider[] { new ScriptedProvider(offers) }, new FixedTimeProvider(Now));

    private static FlightSearchCriteria Criteria(DateOnly departureDate) =>
        new(
            new Airport("EZE", "Ministro Pistarini", "Buenos Aires", "AR"),
            new Airport("COR", "Ingeniero Ambrosio Taravella", "Córdoba", "AR"),
            departureDate,
            1,
            CabinClass.Economy);

    private static FlightOffer Offer(DateTimeOffset departure) =>
        new(
            Guid.NewGuid(),
            "Scripted",
            "GA1001",
            new Airport("EZE", "Ministro Pistarini", "Buenos Aires", "AR"),
            new Airport("COR", "Ingeniero Ambrosio Taravella", "Córdoba", "AR"),
            departure,
            departure.AddHours(2),
            CabinClass.Economy,
            1,
            100m,
            "USD");

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow.ToUniversalTime();
    }

    private sealed class ScriptedProvider(IReadOnlyList<FlightOffer> offers) : IFlightProvider
    {
        public string Name => "Scripted";

        public Task<IReadOnlyList<FlightOffer>> SearchAsync(
            FlightSearchCriteria criteria,
            CancellationToken cancellationToken)
        {
            var matches = offers
                .Where(offer => DateOnly.FromDateTime(offer.DepartureUtc.DateTime) == criteria.DepartureDate)
                .ToArray();

            return Task.FromResult<IReadOnlyList<FlightOffer>>(matches);
        }
    }
}
