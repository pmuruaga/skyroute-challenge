using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Common;
using SkyRoute.Infrastructure.Providers;

namespace SkyRoute.Infrastructure.Providers.BudgetWings;

internal static class BudgetWingsMockData
{
    internal const string PromoFlightNumber = "BW9001";

    private const decimal FareFactor = 0.75m;
    private const decimal PromoEconomyBase = 20m;

    private static readonly decimal[] EconomyDeltas = [0m, 20m, -15m, 35m, 10m];

    public static IReadOnlyList<RawFlight> Create(FlightSearchCriteria criteria)
    {
        var flights = RoutePlan.Create(criteria, "BW", FareFactor, EconomyDeltas);
        if (!IsAepCor(criteria.Origin.Code, criteria.Destination.Code))
            return flights;

        return [..flights, PromoFlight(criteria)];
    }

    private static RawFlight PromoFlight(FlightSearchCriteria criteria)
    {
        var duration = RoutePlan.GetBlockMinutes(criteria.Origin, criteria.Destination);
        var (departure, arrival) = RoutePlan.Schedule(
            criteria.Origin,
            criteria.Destination,
            criteria.DepartureDate,
            new TimeOnly(9, 5),
            duration);

        var baseFare = PriceRounding.Round(PromoEconomyBase * RoutePlan.CabinMultiplier(criteria.Cabin));
        return new RawFlight(PromoFlightNumber, departure, arrival, baseFare);
    }

    private static bool IsAepCor(string origin, string destination)
    {
        var pair = string.CompareOrdinal(origin, destination) <= 0
            ? (origin, destination)
            : (destination, origin);

        return pair == ("AEP", "COR");
    }
}
