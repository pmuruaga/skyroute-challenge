namespace SkyRoute.Application.Airports;

public sealed record AirportDto(
    string Code,
    string Name,
    string City,
    string CountryCode,
    string CountryName);
