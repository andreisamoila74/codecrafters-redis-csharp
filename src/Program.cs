Console.WriteLine("Logs from your program will appear here!");

var cache = new RedisCache();
var commands = new ICommand[]
{
    new PingCommand(), new EchoCommand(), new SetCommand(), new GetCommand(),
    new RPushCommand(), new LPushCommand(), new LRangeCommand(), new LLenCommand(),
    new LPopCommand(),
}.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);

new EventLoop(6379, commands, cache).Run();
