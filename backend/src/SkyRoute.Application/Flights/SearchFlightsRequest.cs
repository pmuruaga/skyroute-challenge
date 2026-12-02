using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Flights;

public sealed record SearchFlightsRequest(
    string Origin,
    string Destination,
    DateOnly DepartureDate,
    int Passengers,
    CabinClass Cabin);
