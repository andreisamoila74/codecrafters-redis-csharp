sealed class LRangeCommand : ICommand
{
    public string Name => "LRANGE";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length != 4)
            return Resp.Error("wrong number of arguments for 'lrange' command");

        if (!int.TryParse(args[2], out int start) || !int.TryParse(args[3], out int stop))
            return Resp.Error("value is not an integer or out of range");

        RedisValue? value = cache.Get(args[1]);
        if (value is null)
            return Resp.Array([]);
        if (value is not RedisListValue list)
            return Resp.WrongType();

        int count = list.Values.Count;

        if (start < 0) start += count;
        if (stop < 0) stop += count;
        if (start < 0) start = 0;
        if (stop >= count) stop = count - 1;

        if (start > stop)
            return Resp.Array([]);

        return Resp.Array(list.Values.GetRange(start, stop - start + 1));
    }
}