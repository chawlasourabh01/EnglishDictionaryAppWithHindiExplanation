using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace DictionaryApp.Services;

public sealed class MyMemoryTranslationService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public MyMemoryTranslationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> TranslateToHindiAsync(
        string text,
        string? email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "No text available for translation.";
        }

        var query = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair=en|hi";
        if (!string.IsNullOrWhiteSpace(email))
        {
            query += $"&de={Uri.EscapeDataString(email)}";
        }

        using var response = await _httpClient.GetAsync(query, cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new InvalidOperationException("MyMemory free limit reached. Try again later or add your email for a higher free limit.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"MyMemory request failed ({(int)response.StatusCode}). {details}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<MyMemoryResponse>(stream, SerializerOptions, cancellationToken);
        var translatedText = payload?.ResponseData?.TranslatedText;

        return string.IsNullOrWhiteSpace(translatedText)
            ? "Hindi translation not available."
            : translatedText;
    }

    private sealed class MyMemoryResponse
    {
        public MyMemoryResponseData? ResponseData { get; init; }
    }

    private sealed class MyMemoryResponseData
    {
        public string? TranslatedText { get; init; }
    }
}
