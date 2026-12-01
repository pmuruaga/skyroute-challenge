using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Common;
using SkyRoute.Infrastructure.Airports;

namespace SkyRoute.UnitTests.Airports;

public class InMemoryAirportCatalogTests
{
    private readonly InMemoryAirportCatalog _catalog = new();

    [Fact]
    public void Catalog_contains_the_six_airports()
    {
        var codes = _catalog.GetAll().Select(airport => airport.Code);

        Assert.Equal(["EZE", "AEP", "COR", "MDZ", "GRU", "MAD"], codes);
        Assert.Equal("Ministro Pistarini", _catalog.FindByCode("eze")!.Name);
        Assert.Equal("São Paulo", _catalog.FindByCode("GRU")!.City);
        Assert.Equal("España", _catalog.FindByCode("mad")!.CountryName);
        Assert.Null(_catalog.FindByCode("JFK"));
    }

    [Fact]
    public void A_route_is_domestic_when_both_airports_share_a_country()
    {
        var eze = _catalog.FindByCode("EZE")!;
        var cor = _catalog.FindByCode("COR")!;
        var gru = _catalog.FindByCode("GRU")!;
        var aep = _catalog.FindByCode("AEP")!;
        var mad = _catalog.FindByCode("MAD")!;
        var lisbon = new Airport("LIS", "Humberto Delgado", "Lisboa", "PT");
        var porto = new Airport("OPO", "Francisco Sá Carneiro", "Porto", "PT");

        Assert.True(Airport.IsDomesticRoute(eze, cor));
        Assert.False(Airport.IsDomesticRoute(eze, gru));
        Assert.False(Airport.IsDomesticRoute(aep, mad));
        Assert.True(Airport.IsDomesticRoute(lisbon, porto));
        Assert.Equal(DocumentType.NationalId, Airport.RequiredDocument(eze, cor));
        Assert.Equal(DocumentType.Passport, Airport.RequiredDocument(eze, gru));
    }
}
