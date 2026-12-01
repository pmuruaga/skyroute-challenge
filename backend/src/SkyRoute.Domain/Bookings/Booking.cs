using SkyRoute.Domain.Flights;

namespace SkyRoute.Domain.Bookings;

public sealed class Booking
{
    private Booking(BookingReference reference, FlightOffer offer, Passenger passenger, DateTimeOffset createdAtUtc)
    {
        Reference = reference;
        Offer = offer;
        Passenger = passenger;
        CreatedAtUtc = createdAtUtc;
        Status = BookingStatus.Confirmed;
    }

    public BookingReference Reference { get; }

    public FlightOffer Offer { get; }

    public Passenger Passenger { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public BookingStatus Status { get; }

    public static Booking Confirm(
        FlightOffer offer,
        Passenger passenger,
        DateTimeOffset createdAtUtc,
        BookingReference? reference = null)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(passenger);

        return new Booking(reference ?? BookingReference.Generate(), offer, passenger, createdAtUtc);
    }
}
