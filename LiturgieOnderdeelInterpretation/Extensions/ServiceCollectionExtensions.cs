using Microsoft.Extensions.DependencyInjection;

namespace GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInterpreters(this IServiceCollection services)
    {
        services.AddScoped<SchriftlezingInterpreter>();
        services.AddScoped<LiedInterpreter>();
        return services;
    }
}
