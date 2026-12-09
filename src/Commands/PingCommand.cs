sealed class PingCommand : ICommand
{
    public string Name => "PING";

    public string Execute(string[] args, RedisCache cache) => Resp.SimpleString("PONG");
}