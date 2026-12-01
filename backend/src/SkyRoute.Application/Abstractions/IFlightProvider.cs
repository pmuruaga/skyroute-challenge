using SkyRoute.Domain.Flights;

namespace SkyRoute.Application.Abstractions;

public interface IFlightProvider
{
    string Name { get; }

    Task<IReadOnlyList<FlightOffer>> SearchAsync(FlightSearchCriteria criteria, CancellationToken cancellationToken);
}
