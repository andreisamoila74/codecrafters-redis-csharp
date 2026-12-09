sealed class RPushCommand : ICommand
{
    public string Name => "RPUSH";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length < 3)
            return Resp.Error("wrong number of arguments for 'rpush' command");

        RedisListValue? list = cache.GetOrCreateList(args[1]);
        if (list is null)
            return Resp.WrongType();

        list.Values.AddRange(args[2..]);
        return Resp.Integer(list.Values.Count);
    }
}