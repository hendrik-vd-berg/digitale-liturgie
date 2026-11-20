using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi.Dto;
using GKU.PortaalApi.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace GKU.PortaalApi.Services;

public class ApiClient(ILogger<ApiClient> logger, HttpClient httpClient, IMemoryCache cache)
{
    private readonly ILogger _logger = logger;
    private readonly HttpClient _httpClient = httpClient;
    private readonly IMemoryCache _cache = cache;
    private static readonly Lazy<ServiceDtoJsonSerializerContext> _serviceDtoJsonSerializerContext = new(() => new ServiceDtoJsonSerializerContext(new JsonSerializerOptions() { PropertyNameCaseInsensitive = true }));
    private static readonly Lazy<DateDtoJsonSerializerContext> _dateDtoJsonSerializerContext = new(() => new DateDtoJsonSerializerContext(new JsonSerializerOptions() { PropertyNameCaseInsensitive = true }));

    public async Task<ServiceDto> GetAsync(Kerk kerk)
    {
        _logger.LogInformation("Attempting to get churchdash data for church {kerkId}", kerk);
        string query = $"services/current/{(int)kerk}";

        return GetFromCache<ServiceDto>(query)
            ?? StoreInCache(query, await GetServiceFromApiAsync(query));
    }

    public async Task<ServiceDto> GetServiceByIdAsync(int serviceId)
    {
        _logger.LogInformation("Attempting to get churchdash data for service {id}", serviceId);
        string query = $"services/{serviceId}";

        return GetFromCache<ServiceDto>(query)
            ?? StoreInCache(query, await GetServiceFromApiAsync(query));
    }

    public async Task<DateDto[]> GetDaysAsync(Kerk kerk, DateOnly startDate, DateOnly endDate)
    {
        _logger.LogInformation("Attempting to get churchdash data for church {kerkId} within daterange {startDate}-{endDate}", kerk, startDate, endDate);
        string query = $"days?churchId={(int)kerk}&startDate={startDate:dd-MM-yyyy}&endDate={endDate:dd-MM-yyyy}";

        return GetFromCache<DateDto[]>(query)
            ?? StoreInCache(query, await GetDatesFromApiAsync(query));
    }

    private async Task<ServiceDto> GetServiceFromApiAsync(string query)
    {
        var response = await _httpClient.GetAsync(query);
        response.EnsureSuccessStatusCode();
        var stream = await response.Content.ReadAsStreamAsync();
        return (await JsonSerializer.DeserializeAsync<ServiceDto>(stream, _serviceDtoJsonSerializerContext.Value.ServiceDto))!;
    }

    private async Task<DateDto[]> GetDatesFromApiAsync(string query)
    {
        var response = await _httpClient.GetAsync(query);
        response.EnsureSuccessStatusCode();
        using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsyncEnumerable<DateDto>(stream, _dateDtoJsonSerializerContext.Value.DateDto, false).ToArrayAsync();
    }

    private T? GetFromCache<T>(string cacheKey) where T : class
    {
        _logger.LogInformation("Attempting to get data from cache with key {cacheKey}", cacheKey);
        if (_cache.TryGetValue(cacheKey, out T result))
        {
            _logger.LogInformation("Successfully retrieved data from cache with key {cacheKey}", cacheKey);
            return result!;
        }
        _logger.LogInformation("Unable to get data from cache with key {cacheKey}", cacheKey);
        return null;
    }

    private T StoreInCache<T>(string cacheKey, T value) where T : class
    {
        _logger.LogInformation("Storing data to cache with key {cacheKey}", cacheKey);
        return _cache.Set(cacheKey, value, TimeSpan.FromMinutes(5));
    }

    private async Task<string?> FetchAsync(string url)
    {
        _logger.LogInformation("Attempting to fetch data from api, url: {url}", url);
        using HttpResponseMessage? responseMessage = await _httpClient.GetAsync(url);
        if (!responseMessage.IsSuccessStatusCode)
        {
            _logger.LogWarning("Fetching data from api, url: {url} result in HTTP error response with statuscode {statusCode}", url, responseMessage.StatusCode);
            return null;
        }

        string json = await responseMessage.Content.ReadAsStringAsync();
        _logger.LogInformation("Successfully fetched {contentLength} characters from url: {url}", json.Length, url);

        return json;
    }
}