using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;

namespace SpaceQuiz.Tests;

public class NasaApodServiceTests
{
    [Fact]
    public async Task GetTodayAsync_UsesCachedResponseWithoutRequestingApi()
    {
        var key = TodayCacheKey;
        var js = new TestJsRuntime();
        js.Storage[key] = JsonSerializer.Serialize(new NasaApod(
            TodayDate,
            "Explanation",
            "image",
            "Nebula",
            "https://example.test/nebula.jpg",
            null));
        var handler = new StubHttpMessageHandler(_ => throw new InvalidOperationException("Cache should avoid a request."));
        var service = CreateService(handler, js);

        var result = await service.GetTodayAsync();

        Assert.Equal("Nebula", result?.Title);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task GetTodayAsync_FetchesAndCachesVideoThumbnail()
    {
        var js = new TestJsRuntime();
        var handler = new StubHttpMessageHandler(request =>
        {
            Assert.Contains("api_key=TEST-KEY", request.RequestUri!.Query);
            Assert.Contains("thumbs=true", request.RequestUri.Query);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new NasaApod(
                    TodayDate,
                    "Explanation",
                    "video",
                    "Eclipse",
                    "https://example.test/video",
                    "https://example.test/thumb.jpg")),
            };
        });
        var service = CreateService(handler, js, "TEST-KEY");

        var result = await service.GetTodayAsync();

        Assert.Equal("Eclipse", result?.Title);
        Assert.Equal("https://example.test/thumb.jpg", result?.ThumbnailUrl);
        Assert.Contains(TodayCacheKey, js.Storage.Keys);
    }

    [Fact]
    public async Task GetTodayAsync_ReturnsNullWhenApiFails()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        var service = CreateService(handler, new TestJsRuntime());

        var result = await service.GetTodayAsync();

        Assert.Null(result);
    }

    private static string TodayCacheKey => $"spacequiz-apod-{DateTime.UtcNow:yyyy-MM-dd}";
    private static string TodayDate => DateTime.UtcNow.ToString("yyyy-MM-dd");

    private static NasaApodService CreateService(
        HttpMessageHandler handler,
        IJSRuntime js,
        string apiKey = "DEMO_KEY")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NasaApod:ApiKey"] = apiKey })
            .Build();
        return new NasaApodService(new HttpClient(handler), configuration, js);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(responseFactory(request));
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Usage",
        "BL0016",
        Justification = "This test double maps localStorage calls in memory and does not invoke browser interop.")]
    private sealed class TestJsRuntime : IJSRuntime
    {
        public Dictionary<string, string> Storage { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            ValueTask.FromResult(Invoke<TValue>(identifier, args));

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[]? args) => ValueTask.FromResult(Invoke<TValue>(identifier, args));

        private TValue Invoke<TValue>(string identifier, object?[]? args)
        {
            if (identifier == "localStorage.getItem")
                return (TValue)(object?)Storage.GetValueOrDefault((string)args![0]!)!;

            if (identifier == "localStorage.setItem")
            {
                Storage[(string)args![0]!] = (string)args[1]!;
                return default!;
            }

            throw new NotSupportedException(identifier);
        }
    }
}
