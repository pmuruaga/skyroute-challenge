using SkyRoute.Application.Flights;
using SkyRoute.Domain.Bookings;
using SkyRoute.Domain.Common;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Bookings;

public sealed record BookingDto(
    string Reference,
    BookingStatus Status,
    DateTimeOffset CreatedAt,
    BookingFlightDto Flight,
    BookingPassengerDto Passenger,
    PriceDto Price);

public sealed record BookingFlightDto(
    string Provider,
    string FlightNumber,
    AirportCityDto Origin,
    AirportCityDto Destination,
    DateTimeOffset DepartureTime,
    DateTimeOffset ArrivalTime,
    CabinClass Cabin);

public sealed record BookingPassengerDto(
    string FullName,
    string Email,
    DocumentType DocumentType,
    string DocumentNumber);
