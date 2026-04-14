using System.Net.Http;
using System.Text.Json;

namespace DictionaryApp.Services;

public sealed class WordSuggestionService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public WordSuggestionService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<string>> GetSuggestionsAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var url = $"https://api.datamuse.com/sug?s={Uri.EscapeDataString(query)}&max=8";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var items = await JsonSerializer.DeserializeAsync<List<SuggestionItem>>(stream, SerializerOptions, cancellationToken);

        return items?
            .Select(static item => item.Word)
            .Where(static word => !string.IsNullOrWhiteSpace(word))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];
    }

    private sealed class SuggestionItem
    {
        public required string Word { get; init; }
    }
}
