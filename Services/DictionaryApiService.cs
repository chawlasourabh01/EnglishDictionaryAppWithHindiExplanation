using DictionaryApp.Models;
using System.Net.Http;
using System.Net;
using System.Text.Json;

namespace DictionaryApp.Services;

public sealed class DictionaryApiService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public DictionaryApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DictionaryApiResult> GetWordDataAsync(string word, CancellationToken cancellationToken = default)
    {
        var encodedWord = Uri.EscapeDataString(word);
        using var response = await _httpClient.GetAsync(
            $"https://api.dictionaryapi.dev/api/v2/entries/en/{encodedWord}",
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException($"No dictionary result found for '{word}'.");
        }

        response.EnsureSuccessStatusCode();

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var entries = await JsonSerializer.DeserializeAsync<List<DictionaryApiEntryDto>>(
            responseStream,
            SerializerOptions,
            cancellationToken);

        var entry = entries?.FirstOrDefault()
            ?? throw new InvalidOperationException("Dictionary API returned an empty response.");

        var definitions = entry.Meanings
            .SelectMany(meaning => meaning.Definitions.Select(definition => new DefinitionItem
            {
                PartOfSpeech = meaning.PartOfSpeech,
                Meaning = definition.Definition,
                Example = definition.Example
            }))
            .Take(6)
            .ToList();

        var synonyms = entry.Meanings
            .SelectMany(meaning => meaning.Synonyms.Concat(meaning.Definitions.SelectMany(definition => definition.Synonyms)))
            .Where(synonym => !string.IsNullOrWhiteSpace(synonym))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        if (definitions.Count == 0)
        {
            throw new InvalidOperationException("Definitions were missing in the dictionary response.");
        }

        return new DictionaryApiResult(
            entry.Word,
            entry.Phonetic ?? entry.Phonetics.FirstOrDefault(static p => !string.IsNullOrWhiteSpace(p.Text))?.Text,
            definitions,
            synonyms);
    }

    private sealed class DictionaryApiEntryDto
    {
        public required string Word { get; init; }

        public string? Phonetic { get; init; }

        public List<PhoneticDto> Phonetics { get; init; } = [];

        public List<MeaningDto> Meanings { get; init; } = [];
    }

    private sealed class PhoneticDto
    {
        public string? Text { get; init; }
    }

    private sealed class MeaningDto
    {
        public required string PartOfSpeech { get; init; }

        public List<DefinitionDto> Definitions { get; init; } = [];

        public List<string> Synonyms { get; init; } = [];
    }

    private sealed class DefinitionDto
    {
        public required string Definition { get; init; }

        public string? Example { get; init; }

        public List<string> Synonyms { get; init; } = [];
    }
}
