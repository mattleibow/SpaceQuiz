using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace SpaceQuiz;

public sealed record NasaApod(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("explanation")] string Explanation,
    [property: JsonPropertyName("media_type")] string MediaType,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl);

public sealed class NasaApodService(HttpClient http, IConfiguration configuration, IJSRuntime js)
{
    public async Task<NasaApod?> GetTodayAsync()
    {
        var cacheKey = $"spacequiz-apod-{DateTime.UtcNow:yyyy-MM-dd}";
        try
        {
            var cached = await ReadCachedApodAsync(cacheKey);
            if (IsValidApod(cached))
                return cached;

            var apiKey = configuration["NasaApod:ApiKey"] ?? "DEMO_KEY";
            var requestUri = $"https://api.nasa.gov/planetary/apod?api_key={Uri.EscapeDataString(apiKey)}&thumbs=true";
            var result = await http.GetFromJsonAsync<NasaApod>(requestUri);
            if (result is null || !IsValidApod(result))
                return null;

            await CacheApodAsync(cacheKey, result);
            return result;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    private static bool IsValidApod(NasaApod? result) =>
        result is not null &&
        !string.IsNullOrWhiteSpace(result.Title) &&
        !string.IsNullOrWhiteSpace(result.Url) &&
        (result.MediaType == "image" || result.MediaType == "video");

    private async Task<NasaApod?> ReadCachedApodAsync(string cacheKey)
    {
        try
        {
            var cachedJson = await js.InvokeAsync<string?>("localStorage.getItem", cacheKey);
            return string.IsNullOrEmpty(cachedJson) ? null : JsonSerializer.Deserialize<NasaApod>(cachedJson);
        }
        catch (JSException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task CacheApodAsync(string cacheKey, NasaApod result)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", cacheKey, JsonSerializer.Serialize(result));
        }
        catch (JSException)
        {
        }
    }
}
