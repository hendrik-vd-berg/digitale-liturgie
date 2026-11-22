using System.Text.Json;
using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi.Dto;
using GKU.PortaalApi.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace GKU.PortaalApi.Services;

public sealed partial class ApiClient(ILogger<ApiClient> logger, HttpClient httpClient, IMemoryCache cache) : IPortaalApiClient
{
    private static readonly ServiceDtoJsonSerializerContext ServiceJson = new(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    private static readonly DateDtoJsonSerializerContext DateJson = new(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    private static readonly AnnouncementDtoJsonSerializerContext AnnouncementJson = new(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<ServiceDto> GetAsync(Kerk kerk, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = $"services/current/{(int)kerk}";
        LogFetchingCurrentService(logger, kerk);
        var service = await GetServiceFromApiAsync(query, cancellationToken);
        if (service.ChurchId != (int)kerk)
        {
            throw new JsonException($"Het GKU-portaal retourneerde een dienst voor kerk-ID {service.ChurchId} in plaats van {(int)kerk}.");
        }
        return service;
    }

    public async Task<ServiceDto> GetServiceByIdAsync(int serviceId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(serviceId);

        var query = $"services/{serviceId}";
        LogFetchingService(logger, serviceId);
        var service = await GetOrFetchServiceAsync(query, cancellationToken);
        if (service.Id != serviceId)
        {
            throw new JsonException($"Het GKU-portaal retourneerde een ander dienst-ID dan {serviceId}.");
        }
        return service;
    }

    public async Task<AnnouncementDto[]> GetAnnouncementsTodayAsync(Kerk kerk, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = $"announcements/today/{(int)kerk}";
        LogFetchingAnnouncements(logger, kerk);

        using var response = await httpClient.GetAsync(query, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var announcements = await JsonSerializer.DeserializeAsync(stream, AnnouncementJson.AnnouncementDtoArray, cancellationToken);
        if (announcements is null || announcements.Any(announcement => announcement is null))
        {
            throw new JsonException("Het GKU-portaal retourneerde geen geldige lijst met afkondigingen.");
        }

        return announcements;
    }

    public async Task<DateDto[]> GetDaysAsync(Kerk kerk, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (endDate < startDate)
        {
            throw new ArgumentException("De einddatum mag niet voor de begindatum liggen.", nameof(endDate));
        }

        var query = $"days?churchId={(int)kerk}&startDate={startDate:dd-MM-yyyy}&endDate={endDate:dd-MM-yyyy}";
        LogFetchingDays(logger, kerk, startDate, endDate);
        if (GetFromCache<DateDto[]>(query) is { } cached)
        {
            return cached;
        }

        using var response = await httpClient.GetAsync(query, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var days = new List<DateDto>();
        await foreach (var day in JsonSerializer.DeserializeAsyncEnumerable(stream, DateJson.DateDto, cancellationToken: cancellationToken))
        {
            if (day is null)
            {
                throw new JsonException("Het GKU-portaal retourneerde een lege dag in de lijst.");
            }

            days.Add(day);
        }

        return StoreInCache(query, days.ToArray());
    }

    private async Task<ServiceDto> GetOrFetchServiceAsync(string query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (GetFromCache<ServiceDto>(query) is { } cached)
        {
            return cached;
        }

        return StoreInCache(query, await GetServiceFromApiAsync(query, cancellationToken));
    }

    private async Task<ServiceDto> GetServiceFromApiAsync(string query, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(query, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var service = await JsonSerializer.DeserializeAsync(stream, ServiceJson.ServiceDto, cancellationToken);
        if (service?.Id is not > 0)
        {
            throw new JsonException("Het GKU-portaal retourneerde geen geldige dienst-ID.");
        }
        return service;
    }

    private T? GetFromCache<T>(string cacheKey) where T : class
    {
        if (cache.TryGetValue<T>(cacheKey, out var cached) && cached is not null)
        {
            LogCacheHit(logger, cacheKey);
            return cached;
        }

        return null;
    }

    private T StoreInCache<T>(string cacheKey, T value) where T : class
    {
        cache.Set(cacheKey, value, CacheDuration);
        return value;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Ophalen van actuele dienst voor kerk {Kerk}")]
    private static partial void LogFetchingCurrentService(ILogger logger, Kerk kerk);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Ophalen van dienst {ServiceId}")]
    private static partial void LogFetchingService(ILogger logger, int serviceId);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Ophalen van afkondigingen voor kerk {Kerk}")]
    private static partial void LogFetchingAnnouncements(ILogger logger, Kerk kerk);

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "Ophalen van dagen voor kerk {Kerk} van {StartDate} tot {EndDate}")]
    private static partial void LogFetchingDays(ILogger logger, Kerk kerk, DateOnly startDate, DateOnly endDate);

    [LoggerMessage(EventId = 5, Level = LogLevel.Debug, Message = "Cachehit voor GKU-portaalverzoek {CacheKey}")]
    private static partial void LogCacheHit(ILogger logger, string cacheKey);
}
