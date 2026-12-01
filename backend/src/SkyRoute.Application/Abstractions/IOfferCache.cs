using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Abstractions;

public interface IOfferCache
{
    DateTimeOffset Store(IEnumerable<FlightOffer> offers);

    FlightOffer? Find(Guid offerId);
}
