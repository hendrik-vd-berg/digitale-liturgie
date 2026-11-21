using Microsoft.Extensions.DependencyInjection;

namespace GKU.DigitaleLiturgie.BijbelRepository.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBijbelRepository(this IServiceCollection services)
    {
        services.AddScoped<BijbelRepository>();
        services.AddScoped<IBijbelRepository>(provider => provider.GetRequiredService<BijbelRepository>());
        return services;
    }
}
