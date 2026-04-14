using DictionaryApp.Models;
using System.Collections.Concurrent;

namespace DictionaryApp.Services;

public sealed class DictionaryCache
{
    private readonly TimeSpan _ttl;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);

    public DictionaryCache(TimeSpan ttl)
    {
        _ttl = ttl;
    }

    public bool TryGet(string key, out DictionaryLookupResult result)
    {
        if (_cache.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTimeOffset.UtcNow)
        {
            result = entry.Result with { FromCache = true };
            return true;
        }

        result = null!;
        return false;
    }

    public void Set(string key, DictionaryLookupResult result)
    {
        _cache[key] = new CacheEntry(result, DateTimeOffset.UtcNow.Add(_ttl));
    }

    private sealed record CacheEntry(DictionaryLookupResult Result, DateTimeOffset ExpiresAt);
}
