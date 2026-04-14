using DictionaryApp.Models;

namespace DictionaryApp.Services;

public sealed class DictionaryApiResult
{
    public DictionaryApiResult(
        string word,
        string? phonetic,
        IReadOnlyList<DefinitionItem> definitions,
        IReadOnlyList<string> synonyms)
    {
        Word = word;
        Phonetic = phonetic;
        Definitions = definitions;
        Synonyms = synonyms;
    }

    public string Word { get; }

    public string? Phonetic { get; }

    public IReadOnlyList<DefinitionItem> Definitions { get; }

    public IReadOnlyList<string> Synonyms { get; }
}
