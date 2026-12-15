class RedisCache
{
    private record CacheEntry(RedisValue Value, long? ExpiresAt);
    private readonly Dictionary<string, CacheEntry> _cache = [];

    public void Set(string key, RedisValue value, long? ttlMs = null)
    {
        long? expiresAt = ttlMs is null ? null : NowMs() + ttlMs;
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

    public RedisListValue? GetList(string key)
    {
        return Get(key) switch
        {
            null => new RedisListValue([]),
            RedisListValue existing => existing,
            _ => null,
        };
    }

    public RedisListValue? GetOrCreateList(string key)
    {
        switch (Get(key))
        {
            case null:
                var list = new RedisListValue([]);
                Set(key, list);
                return list;
            case RedisListValue existing:
                return existing;
            default:
                return null;
        }
    }

    public void Remove(string key) => _cache.Remove(key);

    private static  bool IsExpired(CacheEntry entry) =>
    entry.ExpiresAt is not null && NowMs() > entry.ExpiresAt;

    public static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
