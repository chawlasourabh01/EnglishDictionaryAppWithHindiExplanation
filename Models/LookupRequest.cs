namespace DictionaryApp.Models;

public sealed class LookupRequest
{
    public LookupRequest(string word, string? email)
    {
        Word = word;
        Email = email;
    }

    public string Word { get; }

    public string? Email { get; }
}
