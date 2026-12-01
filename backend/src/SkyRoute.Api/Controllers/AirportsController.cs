using Microsoft.AspNetCore.Mvc;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Airports;

namespace SkyRoute.Api.Controllers;

[ApiController]
[Route("api/airports")]
public sealed class AirportsController : ControllerBase
{
    private readonly IAirportCatalog _catalog;

    public AirportsController(IAirportCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AirportDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<AirportDto>> GetAll()
    {
        var airports = _catalog.GetAll()
            .Select(airport => new AirportDto(
                airport.Code,
                airport.Name,
                airport.City,
                airport.CountryCode,
                airport.CountryName))
            .ToArray();

        return Ok(airports);
    }
}
