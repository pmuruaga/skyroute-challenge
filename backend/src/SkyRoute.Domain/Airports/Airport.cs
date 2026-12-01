using SkyRoute.Domain.Common;

namespace SkyRoute.Domain.Airports;

public sealed record Airport
{
    public Airport(string code, string name, string city, string countryCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);

        var normalizedCode = code.Trim().ToUpperInvariant();
        var normalizedCountry = countryCode.Trim().ToUpperInvariant();

        if (!IsAsciiLetters(normalizedCode, 3))
            throw new ArgumentException("IATA code must be 3 letters.", nameof(code));

        if (!IsAsciiLetters(normalizedCountry, 2))
            throw new ArgumentException("Country code must be 2 letters.", nameof(countryCode));

        Code = normalizedCode;
        Name = name.Trim();
        City = city.Trim();
        CountryCode = normalizedCountry;
    }

    public string Code { get; }

    public string Name { get; }

    public string City { get; }

    public string CountryCode { get; }

    public string CountryName => CountryCode switch
    {
        "AR" => "Argentina",
        "BR" => "Brasil",
        "ES" => "España",
        _ => CountryCode
    };

    public static bool IsDomesticRoute(Airport origin, Airport destination)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);
        return origin.CountryCode == destination.CountryCode;
    }

    public static DocumentType RequiredDocument(Airport origin, Airport destination) =>
        IsDomesticRoute(origin, destination) ? DocumentType.NationalId : DocumentType.Passport;

    private static bool IsAsciiLetters(string value, int length)
    {
        if (value.Length != length)
            return false;

        foreach (var character in value)
        {
            if (character is < 'A' or > 'Z')
                return false;
        }

        return true;
    }
}
