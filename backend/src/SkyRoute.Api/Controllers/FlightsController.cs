using Microsoft.AspNetCore.Mvc;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Flights;
using SkyRoute.Domain.Airports;

namespace SkyRoute.Api.Controllers;

[ApiController]
[Route("api/flights")]
public sealed class FlightsController : ControllerBase
{
    private readonly FlightSearchService _search;
    private readonly IAirportCatalog _airports;

    public FlightsController(FlightSearchService search, IAirportCatalog airports)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(airports);
        _search = search;
        _airports = airports;
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(FlightSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<FlightSearchResponse>> Search(
        [FromQuery] SearchFlightsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _search.SearchAsync(request, cancellationToken);
        return Ok(ToResponse(request, result));
    }

    private FlightSearchResponse ToResponse(SearchFlightsRequest request, FlightSearchResult result)
    {
        var origin = _airports.FindByCode(request.Origin)
            ?? throw new InvalidOperationException($"Airport '{request.Origin}' was not found after validation.");
        var destination = _airports.FindByCode(request.Destination)
            ?? throw new InvalidOperationException($"Airport '{request.Destination}' was not found after validation.");

        var offers = result.Offers
            .Select(offer => new FlightOfferDto(
                offer.OfferId,
                offer.Provider,
                offer.FlightNumber,
                new AirportCityDto(offer.Origin.Code, offer.Origin.City),
                new AirportCityDto(offer.Destination.Code, offer.Destination.City),
                offer.DepartureUtc,
                offer.ArrivalUtc,
                (int)offer.Duration.TotalMinutes,
                offer.Cabin,
                new PriceDto(offer.PricePerPassenger, offer.Passengers, offer.TotalPrice, offer.Currency)))
            .ToArray();

        return new FlightSearchResponse(
            new SearchCriteriaDto(
                origin.Code,
                destination.Code,
                request.DepartureDate,
                request.Passengers,
                request.Cabin),
            !Airport.IsDomesticRoute(origin, destination),
            Airport.RequiredDocument(origin, destination),
            offers,
            result.OffersExpireAt,
            result.Warnings);
    }
}
