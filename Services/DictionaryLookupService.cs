using DictionaryApp.Models;

namespace DictionaryApp.Services;

public sealed class DictionaryLookupService
{
    private readonly DictionaryApiService _dictionaryApiService;
    private readonly MyMemoryTranslationService _translationService;

    public DictionaryLookupService(
        DictionaryApiService dictionaryApiService,
        MyMemoryTranslationService translationService)
    {
        _dictionaryApiService = dictionaryApiService;
        _translationService = translationService;
    }

    public async Task<DictionaryLookupResult> LookupAsync(LookupRequest request, CancellationToken cancellationToken = default)
    {
        var apiResult = await _dictionaryApiService.GetWordDataAsync(request.Word, cancellationToken);
        var definitionText = string.Join(" ", apiResult.Definitions.Select(d => d.Meaning));
        var hindiMeaning = await _translationService.TranslateToHindiAsync(
            definitionText,
            request.Email,
            cancellationToken);

        var combinedResult = new DictionaryLookupResult
        {
            Phonetic = apiResult.Phonetic,
            HindiMeaning = hindiMeaning,
            Definitions = apiResult.Definitions,
            Synonyms = apiResult.Synonyms.Count == 0 ? [] : apiResult.Synonyms
        };
        return combinedResult;
    }
}
