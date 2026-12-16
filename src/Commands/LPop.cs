sealed class LPopCommand : ICommand
{
    public string Name => "LPOP";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length != 2 && args.Length != 3)
            return Resp.Error("wrong number of arguments for 'lpop' command");

        bool hasCount = args.Length == 3;
        int count = 1;
        if (hasCount)
        {
            if (!int.TryParse(args[2], out count))
                return Resp.Error("value is not an integer or out of range");
            if (count < 0)
                return Resp.Error("value is out of range, must be positive");
        }

        switch (cache.Get(args[1]))
        {
            case null:
                return hasCount ? Resp.NullArray() : Resp.NullBulkString();

            case RedisListValue list:
                int n = Math.Min(count, list.Values.Count);
                List<string> taken = list.Values.GetRange(0, n);
                list.Values.RemoveRange(0, n);

                if (list.Values.Count == 0)
                    cache.Remove(args[1]);
                
                if (hasCount)    
                    return Resp.Array(taken);
                return n == 0 ? Resp.NullBulkString() : Resp.BulkString(taken[0]);

            default:
                return Resp.WrongType();
        }
    }
}
