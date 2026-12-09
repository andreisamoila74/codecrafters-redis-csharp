sealed class SetCommand : ICommand
{
    public string Name => "SET";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length != 3 && args.Length != 5)
            return Resp.Error("wrong number of arguments for 'set' command");

        long? ttlMs = null;
        if (args.Length >= 5)
        {
            if (!long.TryParse(args[4], out long amount))
                return Resp.Error("value is not an integer or out of range");

            string option = args[3].ToUpperInvariant();
            if (option == "EX")
                ttlMs = amount * 1000;
            else if (option == "PX")
                ttlMs = amount;
            else
                return Resp.Error($"unsupported option '{args[3]}'");
        }

        cache.Set(args[1], new RedisStringValue(args[2]), ttlMs);
        return Resp.SimpleString("OK");
    }
}