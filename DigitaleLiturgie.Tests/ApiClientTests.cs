using System.Net;
using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace GKU.DigitaleLiturgie.Tests;

public sealed class ApiClientTests
{
    [Fact]
    public async Task GetAsync_ForwardsCancellationTokenToHttpClient()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new BlockingHandler();
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.example/")
        };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);
        using var cancellation = new CancellationTokenSource();
        var request = client.GetAsync(Kerk.Poort, cancellation.Token);

        try
        {
            var receivedToken = await handler.RequestToken.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True(receivedToken.CanBeCanceled);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request.WaitAsync(TimeSpan.FromSeconds(1)));
        }
        finally
        {
            cancellation.Cancel();
            handler.Release();
            try { await request.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { }
        }
    }

    [Fact]
    public async Task GetAsync_DoesNotReuseStaleCachedCurrentServices()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new SequenceJsonHandler();
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.example/") };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);

        var first = await client.GetAsync(Kerk.Poort);
        var second = await client.GetAsync(Kerk.Poort);

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task GetAsync_DeserializesPortalDayId()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var httpClient = new HttpClient(new JsonHandler("{\"id\":1,\"churchId\":1,\"dayId\":1398}"))
        {
            BaseAddress = new Uri("https://api.example/")
        };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);

        var service = await client.GetAsync(Kerk.Poort);

        Assert.Equal(1398, service.DayId);
    }

    [Fact]
    public async Task GetAsync_RejectsAServiceFromTheWrongChurch()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var httpClient = new HttpClient(new JsonHandler("{\"id\":1,\"churchId\":2}"))
        {
            BaseAddress = new Uri("https://api.example/")
        };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => client.GetAsync(Kerk.Poort));
    }

    [Fact]
    public async Task GetAnnouncementsTodayAsync_UsesProductionRouteAndDeserializesTestShape()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new RecordingJsonHandler("[{\"id\":-1,\"title\":\"Zondagschool\",\"text\":\"Vanmiddag\",\"dayId\":0}]");
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.example/") };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);

        var announcements = await client.GetAnnouncementsTodayAsync(Kerk.Poort);

        Assert.Equal("/announcements/today/1", handler.RequestUri!.PathAndQuery);
        Assert.Single(announcements);
        Assert.Equal("Zondagschool", announcements[0].Title);
        Assert.Equal(0, announcements[0].DayId);
    }

    [Fact]
    public async Task GetDaysAsync_RejectsNullItemsInsteadOfReturningNullableDays()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var httpClient = new HttpClient(new JsonHandler("[null]"))
        {
            BaseAddress = new Uri("https://api.example/")
        };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() =>
            client.GetDaysAsync(Kerk.Poort, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));
    }

    [Fact]
    public async Task GetDaysAsync_RejectsReversedDateRangesBeforeMakingRequest()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var httpClient = new HttpClient(new JsonHandler("[]"))
        {
            BaseAddress = new Uri("https://api.example/")
        };
        var client = new ApiClient(NullLogger<ApiClient>.Instance, httpClient, cache);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.GetDaysAsync(Kerk.Poort, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 31)));
    }

    private sealed class BlockingHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource<CancellationToken> _requestToken = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<HttpResponseMessage> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<CancellationToken> RequestToken => _requestToken.Task;

        public void Release() => _release.TrySetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"id\":1}")
        });

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _requestToken.TrySetResult(cancellationToken);
            return await _release.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class SequenceJsonHandler : HttpMessageHandler
    {
        private int _requestCount;
        public int RequestCount => Volatile.Read(ref _requestCount);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var id = Interlocked.Increment(ref _requestCount);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($"{{\"id\":{id},\"churchId\":1}}", System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class JsonHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
    }

    private sealed class RecordingJsonHandler(string json) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}
