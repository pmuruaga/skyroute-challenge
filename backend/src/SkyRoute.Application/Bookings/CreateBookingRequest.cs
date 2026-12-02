namespace SkyRoute.Application.Bookings;

public sealed record CreateBookingRequest(Guid OfferId, PassengerRequest Passenger);

public sealed record PassengerRequest(string FullName, string Email, string DocumentNumber);
