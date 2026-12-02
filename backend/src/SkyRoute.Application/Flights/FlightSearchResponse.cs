using SkyRoute.Domain.Common;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Flights;

public sealed record FlightSearchResponse(
    SearchCriteriaDto Criteria,
    bool IsInternational,
    DocumentType RequiredDocument,
    IReadOnlyList<FlightOfferDto> Results,
    DateTimeOffset OffersExpireAt,
    IReadOnlyList<ProviderWarning> Warnings);

public sealed record SearchCriteriaDto(
    string Origin,
    string Destination,
    DateOnly DepartureDate,
    int Passengers,
    CabinClass Cabin);

public sealed record FlightOfferDto(
    Guid OfferId,
    string Provider,
    string FlightNumber,
    AirportCityDto Origin,
    AirportCityDto Destination,
    DateTimeOffset DepartureTime,
    DateTimeOffset ArrivalTime,
    int DurationMinutes,
    CabinClass Cabin,
    PriceDto Price);

public sealed record AirportCityDto(string Code, string City);

public sealed record PriceDto(decimal PerPassenger, int Passengers, decimal Total, string Currency);
