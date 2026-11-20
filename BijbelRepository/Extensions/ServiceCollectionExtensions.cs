using Microsoft.Extensions.DependencyInjection;

namespace GKU.DigitaleLiturgie.BijbelRepository.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBijbelRepository(this IServiceCollection services)
    {
        services.AddScoped<BijbelRepository>();
        return services;
    }
}
