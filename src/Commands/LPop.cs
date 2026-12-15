sealed class LPopCommand : ICommand
{
    public string Name => "LPOP";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length != 2)
            return Resp.Error("wrong number of arguments for 'lpop' command");

        switch (cache.Get(args[1]))
        {
            case null:
                return Resp.NullBulkString();

            case RedisListValue list when list.Values.Count > 0:
                string first = list.Values[0];
                list.Values.RemoveAt(0);
                if (list.Values.Count == 0)
                    cache.Remove(args[1]);
                return Resp.BulkString(first);

            case RedisListValue:
                return Resp.NullBulkString();

            default:
                return Resp.WrongType();
        }
    }
}
