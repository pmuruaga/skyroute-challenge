using SkyRoute.Domain.Airports;

namespace SkyRoute.Application.Abstractions;

public interface IAirportCatalog
{
    IReadOnlyList<Airport> GetAll();

    Airport? FindByCode(string code);
}
