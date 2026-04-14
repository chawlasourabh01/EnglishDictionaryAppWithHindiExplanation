namespace DictionaryApp.Models;

public sealed class DefinitionItem
{
    public required string PartOfSpeech { get; init; }

    public required string Meaning { get; init; }

    public string? Example { get; init; }
}
