using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace DictionaryApp.Services;

public sealed class AzureTranslatorService
{
    private readonly HttpClient _httpClient;

    public AzureTranslatorService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> TranslateToHindiAsync(
        string text,
        string endpoint,
        string? apiKey,
        string? region,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "No text available for translation.";
        }

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new InvalidOperationException("Please enter an Azure Translator endpoint.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Please enter an Azure Translator API key.");
        }

        if (string.IsNullOrWhiteSpace(region))
        {
            throw new InvalidOperationException("Please enter an Azure Translator region.");
        }

        var requestUri = endpoint.TrimEnd('/') + "/translate?api-version=3.0&from=en&to=hi";
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(new[]
            {
                new AzureTranslateRequestItem
                {
                    Text = text
                }
            })
        };

        request.Headers.Add("Ocp-Apim-Subscription-Key", apiKey);
        request.Headers.Add("Ocp-Apim-Subscription-Region", region);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Azure Translator request failed ({(int)response.StatusCode}). {details}");
        }

        var payload = await response.Content.ReadFromJsonAsync<List<AzureTranslateResponseItem>>(cancellationToken);
        var translatedText = payload?
            .FirstOrDefault()?
            .Translations?
            .FirstOrDefault(static translation => string.Equals(translation.To, "hi", StringComparison.OrdinalIgnoreCase))?
            .Text;

        return string.IsNullOrWhiteSpace(translatedText)
            ? "Hindi translation not available."
            : translatedText;
    }

    private sealed class AzureTranslateRequestItem
    {
        [JsonPropertyName("Text")]
        public required string Text { get; init; }
    }

    private sealed class AzureTranslateResponseItem
    {
        [JsonPropertyName("translations")]
        public List<AzureTranslationItem>? Translations { get; init; }
    }

    private sealed class AzureTranslationItem
    {
        [JsonPropertyName("text")]
        public string? Text { get; init; }

        [JsonPropertyName("to")]
        public string? To { get; init; }
    }
}
