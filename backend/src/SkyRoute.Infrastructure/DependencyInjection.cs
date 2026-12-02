using Microsoft.Extensions.DependencyInjection;
using SkyRoute.Application.Abstractions;
using SkyRoute.Infrastructure.Airports;
using SkyRoute.Infrastructure.Caching;
using SkyRoute.Infrastructure.Persistence;
using SkyRoute.Infrastructure.Providers.BudgetWings;
using SkyRoute.Infrastructure.Providers.GlobalAir;

namespace SkyRoute.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddSingleton<IAirportCatalog, InMemoryAirportCatalog>();
        services.AddSingleton<IOfferCache, MemoryOfferCache>();
        services.AddSingleton<IBookingRepository, InMemoryBookingRepository>();
        services.AddScoped<IFlightProvider, GlobalAirProvider>();
        services.AddScoped<IFlightProvider, BudgetWingsProvider>();
        return services;
    }
}
