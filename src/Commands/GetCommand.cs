sealed class GetCommand : ICommand
{
    public string Name => "GET";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length != 2)
            return Resp.Error("wrong number of arguments for 'get' command");

        return cache.Get(args[1]) switch
        {
            null => Resp.NullBulkString(),
            RedisStringValue stringValue => Resp.BulkString(stringValue.Value),
            _ => Resp.WrongType(),
        };
    }
}