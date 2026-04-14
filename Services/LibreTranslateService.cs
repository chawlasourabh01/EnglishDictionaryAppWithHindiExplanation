using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace DictionaryApp.Services;

public sealed class LibreTranslateService
{
    private readonly HttpClient _httpClient;

    public LibreTranslateService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> TranslateToHindiAsync(
        string text,
        string baseUrl,
        string? apiKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "No text available for translation.";
        }

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Please enter a LibreTranslate base URL.");
        }

        var endpoint = baseUrl.TrimEnd('/') + "/translate";
        var request = new LibreTranslateRequest
        {
            Q = text,
            Source = "en",
            Target = "hi",
            Format = "text",
            ApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey
        };

        using var response = await _httpClient.PostAsJsonAsync(endpoint, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"LibreTranslate request failed ({(int)response.StatusCode}). {details}");
        }

        var payload = await response.Content.ReadFromJsonAsync<LibreTranslateResponse>(cancellationToken);
        return string.IsNullOrWhiteSpace(payload?.TranslatedText)
            ? "Hindi translation not available."
            : payload.TranslatedText;
    }

    private sealed class LibreTranslateRequest
    {
        [JsonPropertyName("q")]
        public required string Q { get; init; }

        [JsonPropertyName("source")]
        public required string Source { get; init; }

        [JsonPropertyName("target")]
        public required string Target { get; init; }

        [JsonPropertyName("format")]
        public required string Format { get; init; }

        [JsonPropertyName("api_key")]
        public string? ApiKey { get; init; }
    }

    private sealed class LibreTranslateResponse
    {
        [JsonPropertyName("translatedText")]
        public string? TranslatedText { get; init; }
    }
}
