using Microsoft.Extensions.DependencyInjection;
using SkyRoute.Application.Abstractions;
using SkyRoute.Infrastructure.Airports;
using SkyRoute.Infrastructure.Providers.BudgetWings;
using SkyRoute.Infrastructure.Providers.GlobalAir;

namespace SkyRoute.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IAirportCatalog, InMemoryAirportCatalog>();
        services.AddScoped<IFlightProvider, GlobalAirProvider>();
        services.AddScoped<IFlightProvider, BudgetWingsProvider>();
        return services;
    }
}
