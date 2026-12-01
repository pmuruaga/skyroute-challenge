using Microsoft.Extensions.Caching.Memory;
using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Infrastructure.Caching;

public sealed class MemoryOfferCache : IOfferCache
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;
    private readonly TimeProvider _time;

    public MemoryOfferCache(IMemoryCache cache, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(time);
        _cache = cache;
        _time = time;
    }

    public DateTimeOffset Store(IEnumerable<FlightOffer> offers)
    {
        ArgumentNullException.ThrowIfNull(offers);

        var expiresAt = _time.GetUtcNow().Add(Lifetime);
        foreach (var offer in offers)
        {
            _cache.Set(
                CacheKey(offer.OfferId),
                offer,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = Lifetime
                });
        }

        return expiresAt;
    }

    public FlightOffer? Find(Guid offerId) =>
        _cache.TryGetValue(CacheKey(offerId), out FlightOffer? offer) ? offer : null;

    private static string CacheKey(Guid offerId) => $"offer:{offerId}";
}
