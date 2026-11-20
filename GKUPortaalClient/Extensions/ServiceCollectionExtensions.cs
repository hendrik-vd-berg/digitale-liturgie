using GKU.PortaalApi.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace GKU.PortaalApi.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGkuPortaalApiClient(this IServiceCollection services)
    {
        services.AddHttpClient<Services.ApiClient>()
            .ConfigureHttpClient((serviceProvider, httpClient) =>
            {
                var settings = serviceProvider.GetRequiredService<IOptions<ApiClientSettings>>().Value;
                httpClient.BaseAddress = new Uri(settings.Url);
            });
        services.AddOptions<ApiClientSettings>()
            .BindConfiguration("GkuPortaalApi");
        return services;
    }
}
