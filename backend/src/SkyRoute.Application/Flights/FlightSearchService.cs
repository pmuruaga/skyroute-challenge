using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Flights;

public sealed class FlightSearchService
{
    private readonly IReadOnlyList<IFlightProvider> _providers;
    private readonly TimeProvider _time;

    public FlightSearchService(IEnumerable<IFlightProvider> providers, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(time);
        _providers = providers.ToArray();
        _time = time;
    }

    public async Task<IReadOnlyList<FlightOffer>> SearchAsync(
        FlightSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var now = _time.GetUtcNow();
        var batches = await Task.WhenAll(
            _providers.Select(provider => provider.SearchAsync(criteria, cancellationToken)));

        return batches
            .SelectMany(offers => offers)
            .Where(offer => offer.DepartureUtc >= now)
            .ToArray();
    }
}
