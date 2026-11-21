using GKU.PortaalApi.Configuration;
using GKU.PortaalApi.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GKU.PortaalApi.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGkuPortaalApiClient(this IServiceCollection services)
    {
        services.AddOptions<ApiClientSettings>()
            .BindConfiguration("GkuPortaalApi")
            .Validate(settings => Uri.TryCreate(settings.Url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                "GkuPortaalApi:Url must be an absolute HTTP or HTTPS URL.")
            .ValidateOnStart();

        services.AddHttpClient<IPortaalApiClient, ApiClient>()
            .ConfigureHttpClient((serviceProvider, httpClient) =>
            {
                var settings = serviceProvider.GetRequiredService<IOptions<ApiClientSettings>>().Value;
                httpClient.BaseAddress = new Uri(settings.Url);
            });

        return services;
    }
}
