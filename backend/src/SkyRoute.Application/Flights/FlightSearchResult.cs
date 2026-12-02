using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Flights;

public sealed record ProviderWarning(string Provider, string Message);

public sealed record FlightSearchResult(
    IReadOnlyList<FlightOffer> Offers,
    IReadOnlyList<ProviderWarning> Warnings,
    DateTimeOffset OffersExpireAt);
