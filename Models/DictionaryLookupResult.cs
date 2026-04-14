namespace DictionaryApp.Models;

public sealed record DictionaryLookupResult
{
    public string? Phonetic { get; init; }

    public required string HindiMeaning { get; init; }

    public required IReadOnlyList<DefinitionItem> Definitions { get; init; }

    public required IReadOnlyList<string> Synonyms { get; init; }
}
