using FluentValidation;
using Microsoft.Extensions.Logging;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Common;
using SkyRoute.Application.Validation;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Flights;

public sealed class FlightSearchService
{
    private static readonly TimeSpan ProviderTimeout = TimeSpan.FromSeconds(3);

    private readonly IReadOnlyList<IFlightProvider> _providers;
    private readonly TimeProvider _time;
    private readonly IAirportCatalog _airports;
    private readonly IOfferCache _cache;
    private readonly ILogger<FlightSearchService> _logger;
    private readonly SearchFlightsRequestValidator _validator;

    public FlightSearchService(
        IEnumerable<IFlightProvider> providers,
        TimeProvider time,
        IAirportCatalog airports,
        IOfferCache cache,
        ILogger<FlightSearchService> logger,
        SearchFlightsRequestValidator validator)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(airports);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(validator);

        _providers = providers.ToArray();
        _time = time;
        _airports = airports;
        _cache = cache;
        _logger = logger;
        _validator = validator;
    }

    public async Task<FlightSearchResult> SearchAsync(
        SearchFlightsRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var now = _time.GetUtcNow();
        var timeouts = new List<CancellationTokenSource>(_providers.Count);
        var linked = new List<CancellationTokenSource>(_providers.Count);

        try
        {
            // Armed before any await so a test can advance TimeProvider without waiting 3 seconds.
            for (var i = 0; i < _providers.Count; i++)
            {
                var timeout = new CancellationTokenSource(ProviderTimeout, _time);
                timeouts.Add(timeout);
                linked.Add(CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token));
            }

            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var origin = _airports.FindByCode(request.Origin)
                ?? throw new InvalidOperationException($"Airport '{request.Origin}' was not found after validation.");
            var destination = _airports.FindByCode(request.Destination)
                ?? throw new InvalidOperationException($"Airport '{request.Destination}' was not found after validation.");

            var criteria = new FlightSearchCriteria(
                origin,
                destination,
                request.DepartureDate,
                request.Passengers,
                request.Cabin);

            var tasks = new Task<ProviderAttempt>[_providers.Count];
            for (var i = 0; i < _providers.Count; i++)
                tasks[i] = SearchProviderAsync(_providers[i], criteria, cancellationToken, linked[i].Token);

            var attempts = await Task.WhenAll(tasks);

            if (attempts.Length > 0 && attempts.All(attempt => attempt.Failed))
                throw new AllProvidersFailedException();

            var offers = attempts
                .SelectMany(attempt => attempt.Offers ?? [])
                .Where(offer => offer.DepartureUtc >= now)
                .OrderBy(offer => offer.TotalPrice)
                .ToArray();

            var warnings = attempts
                .Select(attempt => attempt.Warning)
                .OfType<ProviderWarning>()
                .ToArray();

            var expiresAt = _cache.Store(offers);
            return new FlightSearchResult(offers, warnings, expiresAt);
        }
        finally
        {
            foreach (var source in linked)
                source.Dispose();

            foreach (var source in timeouts)
                source.Dispose();
        }
    }

    private async Task<ProviderAttempt> SearchProviderAsync(
        IFlightProvider provider,
        FlightSearchCriteria criteria,
        CancellationToken requestToken,
        CancellationToken providerToken)
    {
        try
        {
            var offers = await provider.SearchAsync(criteria, providerToken) ?? [];
            return ProviderAttempt.Success(offers);
        }
        catch (OperationCanceledException) when (requestToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Provider {Provider} did not respond in time.", provider.Name);
            return ProviderAttempt.Failure(new ProviderWarning(provider.Name, "Provider did not respond in time."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Provider {Provider} is unavailable.", provider.Name);
            return ProviderAttempt.Failure(new ProviderWarning(provider.Name, "Provider is unavailable."));
        }
    }

    private sealed record ProviderAttempt(IReadOnlyList<FlightOffer>? Offers, ProviderWarning? Warning)
    {
        public static ProviderAttempt Success(IReadOnlyList<FlightOffer> offers) => new(offers, null);

        public static ProviderAttempt Failure(ProviderWarning warning) => new(null, warning);

        public bool Failed => Warning is not null;
    }
}
