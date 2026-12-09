class RedisCache
{
    private record CacheEntry(RedisValue Value, long? ExpiresAt);
    private readonly Dictionary<string, CacheEntry> _cache = [];

    public void Set(string key, RedisValue value, long? expiresAt = null)
    {
        _cache[key] = new CacheEntry(value, expiresAt);
    }

    public RedisValue? Get(string key)
    {
        if (_cache.TryGetValue(key, out var entry) && !IsExpired(entry))
        {
            return entry.Value;
        }

        _cache.Remove(key);
        return null;
    }

    private static  bool IsExpired(CacheEntry entry) =>
    entry.ExpiresAt is not null && NowMs() > entry.ExpiresAt;

    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
