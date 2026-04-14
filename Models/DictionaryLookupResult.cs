namespace DictionaryApp.Models;

public sealed record DictionaryLookupResult
{
    public required string Word { get; init; }

    public string? Phonetic { get; init; }

    public required string HindiMeaning { get; init; }

    public required IReadOnlyList<DefinitionItem> Definitions { get; init; }

    public required IReadOnlyList<string> Synonyms { get; init; }

    public required bool FromCache { get; init; }

    public required DateTimeOffset CachedAt { get; init; }
}
