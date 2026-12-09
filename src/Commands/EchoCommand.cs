sealed class EchoCommand : ICommand
{
    public string Name => "ECHO";

    public string Execute(string[] args, RedisCache cache)
    {
        if (args.Length != 2)
            return Resp.Error("wrong number of arguments for 'echo' command");

        return Resp.BulkString(args[1]);
    }
}