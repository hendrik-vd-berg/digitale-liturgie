using Microsoft.Extensions.DependencyInjection;

namespace GKU.DigitaleLiturgie.LiedbundelsRepository.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLiedbundelsRepository(this IServiceCollection services)
    {
        services.AddScoped<LiedbundelsRepository>();
        return services;
    }
}
