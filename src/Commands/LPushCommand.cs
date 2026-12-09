sealed class LPushCommand : ICommand
{
    public string Name => "LPUSH";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length < 3)
            return Resp.Error("wrong number of arguments for 'lpush' command");

        RedisListValue? list = cache.GetOrCreateList(args[1]);
        if (list is null)
            return Resp.WrongType();

        list.Values.InsertRange(0, args[2..].Reverse());
        return Resp.Integer(list.Values.Count);
    }
}