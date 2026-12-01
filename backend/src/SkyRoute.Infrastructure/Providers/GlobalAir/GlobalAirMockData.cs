using SkyRoute.Application.Abstractions;
using SkyRoute.Infrastructure.Providers;

namespace SkyRoute.Infrastructure.Providers.GlobalAir;

internal static class GlobalAirMockData
{
    private const decimal FareFactor = 1m;

    private static readonly decimal[] EconomyDeltas = [0m, 20m, -15m, 35m, 10m];

    public static IReadOnlyList<RawFlight> Create(FlightSearchCriteria criteria) =>
        RoutePlan.Create(criteria, "GA", FareFactor, EconomyDeltas);
}
