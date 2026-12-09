abstract record RedisValue;
sealed record RedisStringValue(string Value): RedisValue;
sealed record RedisListValue(List<string> Values): RedisValue;