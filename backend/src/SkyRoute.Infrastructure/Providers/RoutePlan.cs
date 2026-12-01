using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Airports;
using SkyRoute.Domain.Common;
using SkyRoute.Domain.Flights;

namespace SkyRoute.Infrastructure.Providers;

internal sealed record RawFlight(
    string FlightNumber,
    DateTimeOffset Departure,
    DateTimeOffset Arrival,
    decimal BaseFarePerPassenger);

internal static class RoutePlan
{
    private static readonly TimeOnly[] DepartureTimes =
    [
        new(6, 30),
        new(8, 15),
        new(11, 40),
        new(14, 5),
        new(17, 50),
        new(20, 10),
        new(22, 30)
    ];

    private static readonly int[] DurationJitter = [0, 15, -10, 25, -15];

    private static readonly Dictionary<(string From, string To), int> BlockMinutesByPair = new()
    {
        [("AEP", "COR")] = 95,
        [("AEP", "EZE")] = 40,
        [("AEP", "GRU")] = 175,
        [("AEP", "MAD")] = 800,
        [("AEP", "MDZ")] = 115,
        [("COR", "EZE")] = 100,
        [("COR", "GRU")] = 200,
        [("COR", "MAD")] = 830,
        [("COR", "MDZ")] = 80,
        [("EZE", "GRU")] = 180,
        [("EZE", "MAD")] = 795,
        [("EZE", "MDZ")] = 120,
        [("GRU", "MAD")] = 630,
        [("GRU", "MDZ")] = 220,
        [("MAD", "MDZ")] = 850
    };

    private static readonly TimeZoneInfo Argentina = FindTimeZone("America/Argentina/Buenos_Aires", "Argentina Standard Time");
    private static readonly TimeZoneInfo SaoPaulo = FindTimeZone("America/Sao_Paulo", "E. South America Standard Time");
    private static readonly TimeZoneInfo Madrid = FindTimeZone("Europe/Madrid", "Romance Standard Time");

    public static IReadOnlyList<RawFlight> Create(
        FlightSearchCriteria criteria,
        string flightPrefix,
        decimal fareFactor,
        IReadOnlyList<decimal> economyDeltas)
    {
        if (HasNoFlights(criteria.Origin.Code, criteria.Destination.Code))
            return [];

        var count = Random.Shared.Next(3, 6);
        var departureTimes = PickDepartureTimes(count);
        var blockMinutes = GetBlockMinutes(criteria.Origin, criteria.Destination);
        var flights = new RawFlight[count];

        for (var index = 0; index < count; index++)
        {
            var durationMinutes = DurationFor(blockMinutes, index);
            var (departure, arrival) = Schedule(
                criteria.Origin,
                criteria.Destination,
                criteria.DepartureDate,
                departureTimes[index],
                durationMinutes);

            flights[index] = new RawFlight(
                FlightNumber(flightPrefix, criteria.Origin.Code, criteria.Destination.Code, index),
                departure,
                arrival,
                BaseFarePerPassenger(
                    criteria.Origin,
                    criteria.Destination,
                    criteria.Cabin,
                    fareFactor,
                    economyDeltas[index]));
        }

        return flights;
    }

    public static int GetBlockMinutes(Airport origin, Airport destination)
    {
        var key = Normalize(origin.Code, destination.Code);
        if (!BlockMinutesByPair.TryGetValue(key, out var minutes))
            throw new ArgumentException($"No block time for {origin.Code}-{destination.Code}.");

        return minutes;
    }

    public static (DateTimeOffset Departure, DateTimeOffset Arrival) Schedule(
        Airport origin,
        Airport destination,
        DateOnly departureDate,
        TimeOnly departureLocal,
        int durationMinutes)
    {
        var local = DateTime.SpecifyKind(departureDate.ToDateTime(departureLocal), DateTimeKind.Unspecified);
        var originZone = TimeZoneFor(origin);
        var departure = new DateTimeOffset(local, originZone.GetUtcOffset(local));
        var arrival = TimeZoneInfo.ConvertTime(departure.AddMinutes(durationMinutes), TimeZoneFor(destination));
        return (departure, arrival);
    }

    public static decimal BaseFarePerPassenger(
        Airport origin,
        Airport destination,
        CabinClass cabin,
        decimal fareFactor,
        decimal economyDelta)
    {
        var economy = EconomyBase(origin, destination) * fareFactor + economyDelta;
        if (economy <= 0)
            throw new InvalidOperationException("Base fare must be positive.");

        return PriceRounding.Round(economy * CabinMultiplier(cabin));
    }

    public static decimal CabinMultiplier(CabinClass cabin) => cabin switch
    {
        CabinClass.Economy => 1m,
        CabinClass.Business => 2.5m,
        CabinClass.First => 4m,
        _ => throw new ArgumentOutOfRangeException(nameof(cabin))
    };

    private static decimal EconomyBase(Airport origin, Airport destination)
    {
        var minutes = GetBlockMinutes(origin, destination);
        return minutes switch
        {
            < 60 => 85m,
            < 120 => 150m,
            < 180 => 210m,
            < 300 => 320m,
            _ => 600m
        };
    }

    private static int DurationFor(int blockMinutes, int index)
    {
        var minutes = blockMinutes + DurationJitter[index];
        var minimum = Math.Max(30, blockMinutes / 2);
        var maximum = blockMinutes + 45;
        return Math.Clamp(minutes, minimum, maximum);
    }

    private static TimeOnly[] PickDepartureTimes(int count)
    {
        var pool = (TimeOnly[])DepartureTimes.Clone();
        for (var i = pool.Length - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        return pool.Take(count).OrderBy(time => time).ToArray();
    }

    private static string FlightNumber(string prefix, string origin, string destination, int index)
    {
        var hash = 0;
        foreach (var character in origin + destination)
            hash = (hash * 31 + character) % 700;

        return $"{prefix}{1000 + hash + index}";
    }

    private static bool HasNoFlights(string origin, string destination)
    {
        var (from, to) = Normalize(origin, destination);
        return from == "COR" && to == "GRU";
    }

    private static (string From, string To) Normalize(string origin, string destination) =>
        string.CompareOrdinal(origin, destination) <= 0
            ? (origin, destination)
            : (destination, origin);

    private static TimeZoneInfo TimeZoneFor(Airport airport) => airport.CountryCode switch
    {
        "AR" => Argentina,
        "BR" => SaoPaulo,
        "ES" => Madrid,
        _ => throw new ArgumentOutOfRangeException(nameof(airport), airport.CountryCode, "No time zone for this country.")
    };

    private static TimeZoneInfo FindTimeZone(string ianaId, string windowsId)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(ianaId, out var zone))
            return zone;

        return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
    }
}
