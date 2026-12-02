using FluentValidation;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Common;
using SkyRoute.Application.Flights;
using SkyRoute.Application.Validation;
using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Bookings;
using SkyRoute.Domain.Common;

namespace SkyRoute.Application.Bookings;

public sealed class BookingService
{
    private readonly CreateBookingRequestValidator _requestValidator;
    private readonly DocumentNumberValidator _documentValidator;
    private readonly IOfferCache _offers;
    private readonly IBookingRepository _bookings;
    private readonly TimeProvider _time;

    public BookingService(
        CreateBookingRequestValidator requestValidator,
        DocumentNumberValidator documentValidator,
        IOfferCache offers,
        IBookingRepository bookings,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(requestValidator);
        ArgumentNullException.ThrowIfNull(documentValidator);
        ArgumentNullException.ThrowIfNull(offers);
        ArgumentNullException.ThrowIfNull(bookings);
        ArgumentNullException.ThrowIfNull(time);

        _requestValidator = requestValidator;
        _documentValidator = documentValidator;
        _offers = offers;
        _bookings = bookings;
        _time = time;
    }

    public async Task<BookingDto> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _requestValidator.ValidateAndThrowAsync(request, cancellationToken);

        var offer = _offers.Find(request.OfferId);
        if (offer is null)
            throw new NotFoundException("The offer has expired or does not exist. Please search again.");

        var documentType = Airport.RequiredDocument(offer.Origin, offer.Destination);
        await _documentValidator.ValidateAndThrowAsync(
            new DocumentCheck(documentType, request.Passenger.DocumentNumber),
            cancellationToken);

        var passenger = new Passenger(
            request.Passenger.FullName.Trim(),
            request.Passenger.Email.Trim(),
            documentType,
            DocumentRules.Normalize(documentType, request.Passenger.DocumentNumber));

        var booking = Booking.Confirm(offer, passenger, _time.GetUtcNow());
        if (!_bookings.TryAdd(booking))
            throw new InvalidOperationException("The booking reference already exists.");

        return ToDto(booking);
    }

    public BookingDto GetByReference(string reference)
    {
        var booking = string.IsNullOrWhiteSpace(reference) ? null : _bookings.Find(reference);
        if (booking is null)
            throw new NotFoundException("The booking does not exist.");

        return ToDto(booking);
    }

    private static BookingDto ToDto(Booking booking)
    {
        var offer = booking.Offer;
        var passenger = booking.Passenger;

        return new BookingDto(
            booking.Reference.Value,
            booking.Status,
            booking.CreatedAtUtc,
            new BookingFlightDto(
                offer.Provider,
                offer.FlightNumber,
                new AirportCityDto(offer.Origin.Code, offer.Origin.City),
                new AirportCityDto(offer.Destination.Code, offer.Destination.City),
                offer.DepartureUtc,
                offer.ArrivalUtc,
                offer.Cabin),
            new BookingPassengerDto(
                passenger.FullName,
                passenger.Email,
                passenger.DocumentType,
                MaskDocumentNumber(passenger.DocumentNumber)),
            new PriceDto(offer.PricePerPassenger, offer.Passengers, offer.TotalPrice, offer.Currency));
    }

    private static string MaskDocumentNumber(string documentNumber)
    {
        const int visibleCharacters = 4;
        if (documentNumber.Length <= visibleCharacters)
            return documentNumber;

        return new string('*', documentNumber.Length - visibleCharacters) + documentNumber[^visibleCharacters..];
    }
}
