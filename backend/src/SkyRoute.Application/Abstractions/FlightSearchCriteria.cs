using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Abstractions;

public sealed record FlightSearchCriteria(
    Airport Origin,
    Airport Destination,
    DateOnly DepartureDate,
    int Passengers,
    CabinClass Cabin);
