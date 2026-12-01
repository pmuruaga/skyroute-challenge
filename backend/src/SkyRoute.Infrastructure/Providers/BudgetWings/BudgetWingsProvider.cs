using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Flights;
using SkyRoute.Infrastructure.Providers;

namespace SkyRoute.Infrastructure.Providers.BudgetWings;

public sealed class BudgetWingsProvider : IFlightProvider
{
    public string Name => "BudgetWings";

    public async Task<IReadOnlyList<FlightOffer>> SearchAsync(
        FlightSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        await Task.Delay(Random.Shared.Next(200, 801), cancellationToken);

        return BudgetWingsMockData.Create(criteria)
            .Select(flight => ToOffer(criteria, flight))
            .ToArray();
    }

    private FlightOffer ToOffer(FlightSearchCriteria criteria, RawFlight flight)
    {
        var pricePerPassenger = BudgetWingsPricing.Apply(flight.BaseFarePerPassenger);
        return new FlightOffer(
            Guid.NewGuid(),
            Name,
            flight.FlightNumber,
            criteria.Origin,
            criteria.Destination,
            flight.Departure,
            flight.Arrival,
            criteria.Cabin,
            criteria.Passengers,
            pricePerPassenger,
            "USD");
    }
}
