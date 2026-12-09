using System.Net;
using System.Net.Sockets;
using System.Text;

Console.WriteLine("Logs from your program will appear here!");

TcpListener server = new(IPAddress.Any, 6379);
server.Start();

var redisCache = new RedisCache();
var clients = new List<Socket>();
var buffer = new byte[1024];

while (true)
{
    var ready = new List<Socket>(clients) { server.Server };
    Socket.Select(ready, null, null, -1);

    foreach (Socket socket in ready)
    {
        if (socket == server.Server)
        {
            clients.Add(server.AcceptSocket());
            continue;
        }

        int bytesRead;
        try
        {
            bytesRead = socket.Receive(buffer);
            if (bytesRead > 0)
            {
                string request = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                string response = HandleCommand(ParseCommand(request), redisCache);
                SendResponse(socket, response);
            }
        }
        catch (SocketException)
        {
            bytesRead = 0;
        }

        if (bytesRead == 0)
        {
            clients.Remove(socket);
            socket.Close();
        }
    }
}

static string[] ParseCommand(string request)
{
    string[] parts = request.Split("\r\n");
    int count = int.Parse(parts[0].AsSpan(1));

    var args = new string[count];
    for (int i = 0; i < count; i++)
        args[i] = parts[2 + 2 * i];
    return args;
}

static string HandleCommand(string[] args, RedisCache cache) =>
    args[0].ToUpperInvariant() switch
    {
        "PING" => SimpleString("PONG"),
        "ECHO" => BulkString(args[1]),
        "SET" => Set(args, cache),
        "GET" => Get(args[1], cache),
        "RPUSH" => RPush(args, cache),
        "LRANGE" => LRange(args, cache),
        "LPUSH" => LPush(args, cache),
        _ => Error($"unknown command '{args[0]}'"),
    };

static string Set(string[] args, RedisCache cache)
{
    long? expiresAt = null;
    if (args.Length >= 5)
    {
        long amount = long.Parse(args[4]);
        string option = args[3].ToUpperInvariant();

        if (option == "EX")
            expiresAt = NowMs() + amount * 1000;
        else if (option == "PX")
            expiresAt = NowMs() + amount;
        else
            return Error($"unsupported option '{args[3]}'");
    }

    cache.Set(args[1], new RedisStringValue(args[2]), expiresAt);
    return SimpleString("OK");
}

static string Get(string key, RedisCache cache) =>
    cache.Get(key) switch
    {
        null => NullBulkString(),
        RedisStringValue stringValue => BulkString(stringValue.Value),
        _ => NullBulkString(),
    };

static string RPush(string[] args, RedisCache cache)
{
    string key = args[1];
    RedisListValue list;

    switch (cache.Get(key))
    {
        case null:
            list = new RedisListValue([]);
            cache.Set(key, list);
            break;
        case RedisListValue existing:
            list = existing;
            break;
        default:
            return WrongType();
    }

    list.Values.AddRange(args[2..]);
    return Integer(list.Values.Count);
}

static string LRange(string[] args, RedisCache cache)
{
    if (args.Length != 4)
        return Error("wrong number of arguments for 'lrange' command");

    if (!int.TryParse(args[2], out int start) || !int.TryParse(args[3], out int stop))
        return Error("value is not an integer or out of range");

    RedisListValue list;
    switch (cache.Get(args[1]))
    {
        case null:
            return RESPArray([]);
        case RedisListValue existing:
            list = existing;
            break;
        default:
            return WrongType();
    }

    int count = list.Values.Count;

    if (start < 0) start += count;
    if (stop < 0) stop += count;
    if (start < 0) start = 0;
    if (stop >= count) stop = count - 1;

    if (start > stop)
        return RESPArray([]);

    return RESPArray(list.Values.GetRange(start, stop - start + 1));
}

static string LPush(string[] args, RedisCache cache)
{
    string key = args[1];
    RedisListValue listValue;

    switch (cache.Get(key))
    {
        case null:
            listValue = new RedisListValue([]);
            cache.Set(key, listValue);
            break;
        case RedisListValue existing:
            listValue = existing;
            break;
        default:
            return WrongType();
    }

    for (int i = 2; i < args.Length; i++)
    {
        listValue.Values.Insert(0, args[i]);
    }
    return Integer(listValue.Values.Count);
}

static void SendResponse(Socket socket, string response)
{
    Console.WriteLine($"-> {response.Replace("\r\n", "\\r\\n")}");
    socket.Send(Encoding.UTF8.GetBytes(response));
}

static string SimpleString(string value) => $"+{value}\r\n";
static string BulkString(string value) => $"${Encoding.UTF8.GetByteCount(value)}\r\n{value}\r\n";
static string NullBulkString() => "$-1\r\n";
static string Error(string message) => $"-ERR {message}\r\n";
static string Integer(long value) => $":{value}\r\n";
static string RESPArray(IReadOnlyCollection<string> items) =>
    $"*{items.Count}\r\n{string.Concat(items.Select(BulkString))}";
static string WrongType() => Error("WRONGTYPE Operation against a key holding the wrong kind of value");

static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();