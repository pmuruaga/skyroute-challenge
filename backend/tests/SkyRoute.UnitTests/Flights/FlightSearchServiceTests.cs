using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Common;
using SkyRoute.Application.Flights;
using SkyRoute.Application.Validation;
using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Flights;
using SkyRoute.Infrastructure.Airports;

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

        var result = await service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);

        Assert.Equal([later.OfferId], result.Offers.Select(offer => offer.OfferId));
    }

    [Fact]
    public async Task Search_for_tomorrow_keeps_every_flight()
    {
        var morning = Offer(Now.AddDays(1).AddHours(-5));
        var night = Offer(Now.AddDays(1).AddHours(8));
        var service = Service(morning, night);

        var result = await service.SearchAsync(
            Request(DateOnly.FromDateTime(Now.DateTime).AddDays(1)),
            CancellationToken.None);

        Assert.Equal(2, result.Offers.Count);
        Assert.Contains(result.Offers, offer => offer.OfferId == morning.OfferId);
        Assert.Contains(result.Offers, offer => offer.OfferId == night.OfferId);
    }

    [Fact]
    public async Task Search_merges_provider_offers_sorted_by_total_price_without_warnings()
    {
        var expensive = Offer(Now.AddHours(4), 300m, "GlobalAir");
        var cheap = Offer(Now.AddHours(5), 90m, "BudgetWings");
        var service = Service(
            new FixedTimeProvider(Now),
            new ScriptedProvider("GlobalAir", [expensive]),
            new ScriptedProvider("BudgetWings", [cheap]));

        var result = await service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);

        Assert.Equal([cheap.OfferId, expensive.OfferId], result.Offers.Select(offer => offer.OfferId));
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public async Task Provider_exception_keeps_the_other_offers_and_warns_with_its_name()
    {
        var kept = Offer(Now.AddHours(4), 150m);
        var service = Service(
            new FixedTimeProvider(Now),
            new ScriptedProvider("GlobalAir", [kept]),
            new ScriptedProvider("BudgetWings", error: new InvalidOperationException("down")));

        var result = await service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);

        Assert.Equal([kept.OfferId], result.Offers.Select(offer => offer.OfferId));
        var warning = Assert.Single(result.Warnings);
        Assert.Equal("BudgetWings", warning.Provider);
        Assert.Equal("Provider is unavailable.", warning.Message);
    }

    [Fact(Timeout = 5000)]
    public async Task Provider_that_does_not_respond_in_time_warns_and_keeps_the_other_offers()
    {
        var time = new FakeTimeProvider(Now);
        var kept = Offer(Now.AddHours(4), 110m);
        var service = Service(
            time,
            new ScriptedProvider("GlobalAir", [kept]),
            new ScriptedProvider("BudgetWings", hang: true));

        var search = service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);
        time.Advance(TimeSpan.FromSeconds(3));
        var result = await search;

        Assert.Equal([kept.OfferId], result.Offers.Select(offer => offer.OfferId));
        var warning = Assert.Single(result.Warnings);
        Assert.Equal("BudgetWings", warning.Provider);
        Assert.Equal("Provider did not respond in time.", warning.Message);
    }

    [Fact]
    public async Task Search_throws_when_every_provider_fails()
    {
        var service = Service(
            new FixedTimeProvider(Now),
            new ScriptedProvider("GlobalAir", error: new InvalidOperationException("down")),
            new ScriptedProvider("BudgetWings", error: new InvalidOperationException("down")));

        await Assert.ThrowsAsync<AllProvidersFailedException>(() =>
            service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None));
    }

    [Fact]
    public async Task Search_with_only_empty_provider_results_returns_no_offers_and_no_warnings()
    {
        var service = Service(
            new FixedTimeProvider(Now),
            new ScriptedProvider("GlobalAir"),
            new ScriptedProvider("BudgetWings"));

        var result = await service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);

        Assert.Empty(result.Offers);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public async Task Search_stores_offers_until_fifteen_minutes_from_now()
    {
        var offer = Offer(Now.AddHours(4), 120m);
        var (service, cache) = Create(
            new FixedTimeProvider(Now),
            new ScriptedProvider("GlobalAir", [offer]));

        var result = await service.SearchAsync(Request(DateOnly.FromDateTime(Now.DateTime)), CancellationToken.None);

        Assert.Equal(Now.AddMinutes(15), result.OffersExpireAt);
        var stored = cache.Find(offer.OfferId);
        Assert.NotNull(stored);
        Assert.Equal(offer.OfferId, stored.OfferId);
    }

    [Theory]
    [InlineData("EZE", "EZE", 1)]
    [InlineData("ZZZ", "MAD", 1)]
    [InlineData("EZE", "MAD", 0)]
    [InlineData("EZE", "MAD", 10)]
    public async Task Invalid_request_throws_validation_exception(string origin, string destination, int passengers)
    {
        var service = Service();
        var request = Request(DateOnly.FromDateTime(Now.DateTime), origin, destination, passengers);

        await Assert.ThrowsAsync<ValidationException>(() => service.SearchAsync(request, CancellationToken.None));
    }

    private static FlightSearchService Service(params FlightOffer[] offers) =>
        Service(new FixedTimeProvider(Now), new ScriptedProvider("Scripted", offers));

    private static FlightSearchService Service(TimeProvider time, params IFlightProvider[] providers) =>
        Create(time, providers).Service;

    private static (FlightSearchService Service, RecordingOfferCache Cache) Create(
        TimeProvider time,
        params IFlightProvider[] providers)
    {
        var catalog = new InMemoryAirportCatalog();
        var cache = new RecordingOfferCache(time.GetUtcNow().AddMinutes(15));
        var service = new FlightSearchService(
            providers,
            time,
            catalog,
            cache,
            NullLogger<FlightSearchService>.Instance,
            new SearchFlightsRequestValidator(catalog, time));

        return (service, cache);
    }

    private static SearchFlightsRequest Request(
        DateOnly departureDate,
        string origin = "EZE",
        string destination = "COR",
        int passengers = 1) =>
        new(origin, destination, departureDate, passengers, CabinClass.Economy);

    private static FlightOffer Offer(DateTimeOffset departure, decimal pricePerPassenger = 100m, string provider = "Scripted") =>
        new(
            Guid.NewGuid(),
            provider,
            "GA1001",
            new Airport("EZE", "Ministro Pistarini", "Buenos Aires", "AR"),
            new Airport("COR", "Ingeniero Ambrosio Taravella", "Córdoba", "AR"),
            departure,
            departure.AddHours(2),
            CabinClass.Economy,
            1,
            pricePerPassenger,
            "USD");

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow.ToUniversalTime();
    }

    private sealed class RecordingOfferCache(DateTimeOffset expiresAt) : IOfferCache
    {
        private readonly Dictionary<Guid, FlightOffer> _offers = new();

        public DateTimeOffset Store(IEnumerable<FlightOffer> offers)
        {
            foreach (var offer in offers)
                _offers[offer.OfferId] = offer;

            return expiresAt;
        }

        public FlightOffer? Find(Guid offerId) =>
            _offers.TryGetValue(offerId, out var offer) ? offer : null;
    }

    private sealed class ScriptedProvider : IFlightProvider
    {
        private readonly IReadOnlyList<FlightOffer> _offers;
        private readonly Exception? _error;
        private readonly bool _hang;

        public ScriptedProvider(
            string name,
            IReadOnlyList<FlightOffer>? offers = null,
            Exception? error = null,
            bool hang = false)
        {
            Name = name;
            _offers = offers ?? [];
            _error = error;
            _hang = hang;
        }

        public string Name { get; }

        public async Task<IReadOnlyList<FlightOffer>> SearchAsync(
            FlightSearchCriteria criteria,
            CancellationToken cancellationToken)
        {
            if (_hang)
                await Task.Delay(Timeout.Infinite, cancellationToken);

            if (_error is not null)
                throw _error;

            return _offers
                .Where(offer => DateOnly.FromDateTime(offer.DepartureUtc.DateTime) == criteria.DepartureDate)
                .ToArray();
        }
    }
}
