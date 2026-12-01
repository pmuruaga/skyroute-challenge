using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Airports;

namespace SkyRoute.Infrastructure.Airports;

public sealed class InMemoryAirportCatalog : IAirportCatalog
{
    private static readonly Airport[] Airports =
    [
        new("EZE", "Ministro Pistarini", "Buenos Aires", "AR"),
        new("AEP", "Aeroparque Jorge Newbery", "Buenos Aires", "AR"),
        new("COR", "Ingeniero Ambrosio Taravella", "Córdoba", "AR"),
        new("MDZ", "El Plumerillo", "Mendoza", "AR"),
        new("GRU", "Guarulhos", "São Paulo", "BR"),
        new("MAD", "Adolfo Suárez Madrid-Barajas", "Madrid", "ES")
    ];

    private static readonly Dictionary<string, Airport> ByCode =
        Airports.ToDictionary(airport => airport.Code, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Airport> GetAll() => Airports;

    public Airport? FindByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        return ByCode.GetValueOrDefault(code.Trim());
    }
}
