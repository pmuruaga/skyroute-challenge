using SkyRoute.Domain.Airports;

namespace SkyRoute.Domain.Flights;

public sealed record FlightOffer
{
    public FlightOffer(
        Guid offerId,
        string provider,
        string flightNumber,
        Airport origin,
        Airport destination,
        DateTimeOffset departureUtc,
        DateTimeOffset arrivalUtc,
        CabinClass cabin,
        int passengers,
        decimal pricePerPassenger,
        string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(flightNumber);
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        if (passengers < 1)
            throw new ArgumentOutOfRangeException(nameof(passengers), "At least one passenger is required.");

        if (pricePerPassenger < 0)
            throw new ArgumentOutOfRangeException(nameof(pricePerPassenger), "Price cannot be negative.");

        if (arrivalUtc <= departureUtc)
            throw new ArgumentException("Arrival must be after departure.", nameof(arrivalUtc));

        OfferId = offerId;
        Provider = provider;
        FlightNumber = flightNumber;
        Origin = origin;
        Destination = destination;
        DepartureUtc = departureUtc;
        ArrivalUtc = arrivalUtc;
        Cabin = cabin;
        Passengers = passengers;
        PricePerPassenger = pricePerPassenger;
        Currency = currency;
    }

    public Guid OfferId { get; }

    public string Provider { get; }

    public string FlightNumber { get; }

    public Airport Origin { get; }

    public Airport Destination { get; }

    public DateTimeOffset DepartureUtc { get; }

    public DateTimeOffset ArrivalUtc { get; }

    public TimeSpan Duration => ArrivalUtc - DepartureUtc;

    public CabinClass Cabin { get; }

    public int Passengers { get; }

    public decimal PricePerPassenger { get; }

    public decimal TotalPrice => PricePerPassenger * Passengers;

    public string Currency { get; }
}
