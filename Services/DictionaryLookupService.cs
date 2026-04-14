using DictionaryApp.Models;

namespace DictionaryApp.Services;

public sealed class DictionaryLookupService
{
    private readonly DictionaryApiService _dictionaryApiService;
    private readonly MyMemoryTranslationService _translationService;
    private readonly DictionaryCache _cache;

    public DictionaryLookupService(
        DictionaryApiService dictionaryApiService,
        MyMemoryTranslationService translationService,
        DictionaryCache cache)
    {
        _dictionaryApiService = dictionaryApiService;
        _translationService = translationService;
        _cache = cache;
    }

    public async Task<DictionaryLookupResult> LookupAsync(LookupRequest request, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{request.Word}|{request.Email}";

        if (_cache.TryGet(cacheKey, out var cached))
        {
            return cached;
        }

        var apiResult = await _dictionaryApiService.GetWordDataAsync(request.Word, cancellationToken);
        var definitionText = string.Join(" ", apiResult.Definitions.Select(d => d.Meaning));
        var hindiMeaning = await _translationService.TranslateToHindiAsync(
            definitionText,
            request.Email,
            cancellationToken);

        var combinedResult = new DictionaryLookupResult
        {
            Word = apiResult.Word,
            Phonetic = apiResult.Phonetic,
            HindiMeaning = hindiMeaning,
            Definitions = apiResult.Definitions,
            Synonyms = apiResult.Synonyms.Count == 0 ? ["No synonyms found."] : apiResult.Synonyms,
            FromCache = false,
            CachedAt = DateTimeOffset.Now
        };

        _cache.Set(cacheKey, combinedResult);
        return combinedResult;
    }
}
