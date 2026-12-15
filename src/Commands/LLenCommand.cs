sealed class LLenCommand : ICommand
{
    public string Name => "LLEN";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length < 2)
        {
            return Resp.Error("wrong number of args for 'llen' command");
        }

        RedisListValue? list = cache.GetList(args[1]);
        if (list is null)
            return Resp.Integer(0);

        return Resp.Integer(list.Values.Count);
    }
}