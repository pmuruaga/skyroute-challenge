using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Bookings;
using SkyRoute.Application.Common;
using SkyRoute.Application.Validation;
using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Bookings;
using SkyRoute.Domain.Common;
using SkyRoute.Domain.Flights;
using SkyRoute.Infrastructure.Persistence;

namespace SkyRoute.UnitTests.Bookings;

public class BookingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 19, 8, 12, TimeSpan.Zero);
    private static readonly Airport Eze = new("EZE", "Ministro Pistarini", "Buenos Aires", "AR");
    private static readonly Airport Cor = new("COR", "Ingeniero Ambrosio Taravella", "Córdoba", "AR");
    private static readonly Airport Mad = new("MAD", "Adolfo Suárez Madrid-Barajas", "Madrid", "ES");

    [Fact]
    public async Task Domestic_route_with_a_valid_national_id_is_booked_as_national_id()
    {
        var offer = Offer(Eze, Cor);
        var repository = new InMemoryBookingRepository();
        var service = Service(new FakeOfferCache(offer), repository);

        var booking = await service.CreateAsync(Request(offer.OfferId, "12345678"), CancellationToken.None);

        Assert.Equal(DocumentType.NationalId, booking.Passenger.DocumentType);
        Assert.Equal(DocumentType.NationalId, repository.Find(booking.Reference)!.Passenger.DocumentType);
    }

    [Fact]
    public async Task Domestic_route_with_a_passport_number_fails_on_the_document_field()
    {
        var offer = Offer(Eze, Cor);
        var service = Service(new FakeOfferCache(offer));

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(Request(offer.OfferId, "AAB123456"), CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "passenger.documentNumber");
    }

    [Theory]
    [InlineData("12345678", "12345678", "****5678")]
    [InlineData("aab123456", "AAB123456", "*****3456")]
    public async Task International_route_with_a_valid_passport_is_booked_as_passport(
        string documentNumber,
        string storedNumber,
        string maskedNumber)
    {
        var offer = Offer(Eze, Mad);
        var repository = new InMemoryBookingRepository();
        var service = Service(new FakeOfferCache(offer), repository);

        var booking = await service.CreateAsync(Request(offer.OfferId, documentNumber), CancellationToken.None);

        Assert.Equal(DocumentType.Passport, booking.Passenger.DocumentType);
        Assert.Equal(storedNumber, repository.Find(booking.Reference)!.Passenger.DocumentNumber);
        Assert.Equal(maskedNumber, booking.Passenger.DocumentNumber);
    }

    [Fact]
    public async Task International_route_with_an_invalid_passport_fails_on_the_document_field()
    {
        var offer = Offer(Eze, Mad);
        var service = Service(new FakeOfferCache(offer));

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(Request(offer.OfferId, "12345"), CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "passenger.documentNumber");
    }

    [Fact]
    public async Task Missing_offer_throws_not_found()
    {
        var service = Service(new FakeOfferCache());

        var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CreateAsync(Request(Guid.NewGuid(), "AAB123456"), CancellationToken.None));

        Assert.Equal("The offer has expired or does not exist. Please search again.", exception.Message);
    }

    [Fact]
    public async Task Price_comes_from_the_cached_offer_and_the_reference_is_valid()
    {
        var offer = Offer(Eze, Mad, passengers: 2, pricePerPassenger: 690m);
        var service = Service(new FakeOfferCache(offer));

        var booking = await service.CreateAsync(Request(offer.OfferId, "AAB123456"), CancellationToken.None);

        Assert.Equal(690m, booking.Price.PerPassenger);
        Assert.Equal(2, booking.Price.Passengers);
        Assert.Equal(1380m, booking.Price.Total);
        Assert.Equal(offer.PricePerPassenger * offer.Passengers, booking.Price.Total);
        Assert.True(BookingReference.IsValid(booking.Reference));
        Assert.Equal(Now, booking.CreatedAt);
    }

    [Fact]
    public void Get_by_unknown_reference_throws_not_found()
    {
        var service = Service(new FakeOfferCache());

        Assert.Throws<NotFoundException>(() => service.GetByReference("SKY-234567"));
    }

    [Fact]
    public async Task Create_throws_when_the_reference_already_exists()
    {
        var offer = Offer(Eze, Mad);
        var service = Service(new FakeOfferCache(offer), new RejectingBookingRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(Request(offer.OfferId, "AAB123456"), CancellationToken.None));
    }

    private static BookingService Service(FakeOfferCache cache, IBookingRepository? repository = null) =>
        new(
            new CreateBookingRequestValidator(),
            new DocumentNumberValidator(),
            cache,
            repository ?? new InMemoryBookingRepository(),
            new FakeTimeProvider(Now));

    private static CreateBookingRequest Request(Guid offerId, string documentNumber) =>
        new(offerId, new PassengerRequest("Pablo Muruaga", "pablo@example.com", documentNumber));

    private static FlightOffer Offer(
        Airport origin,
        Airport destination,
        int passengers = 1,
        decimal pricePerPassenger = 100m)
    {
        var departure = new DateTimeOffset(2027, 1, 15, 22, 30, 0, TimeSpan.FromHours(-3));
        return new FlightOffer(
            Guid.NewGuid(),
            "GlobalAir",
            "GA1402",
            origin,
            destination,
            departure,
            departure.AddHours(12),
            CabinClass.Economy,
            passengers,
            pricePerPassenger,
            "USD");
    }

    private sealed class FakeOfferCache : IOfferCache
    {
        private readonly Dictionary<Guid, FlightOffer> _offers = new();

        public FakeOfferCache(params FlightOffer[] offers)
        {
            foreach (var offer in offers)
                _offers[offer.OfferId] = offer;
        }

        public DateTimeOffset Store(IEnumerable<FlightOffer> offers)
        {
            foreach (var offer in offers)
                _offers[offer.OfferId] = offer;

            return Now.AddMinutes(15);
        }

        public FlightOffer? Find(Guid offerId) =>
            _offers.TryGetValue(offerId, out var offer) ? offer : null;
    }

    private sealed class RejectingBookingRepository : IBookingRepository
    {
        public bool TryAdd(Booking booking) => false;

        public Booking? Find(string reference) => null;
    }
}
