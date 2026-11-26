using System.Net;
using System.Net.Sockets;
using System.Text;

Console.WriteLine("Logs from your program will appear here!");

TcpListener server = new TcpListener(IPAddress.Any, 6379);
server.Start();

var redisCache = new Dictionary<string, CacheEntry>();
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

// "*3\r\n$3\r\nSET\r\n$3\r\nfoo\r\n$3\r\nbar\r\n"  ->  ["SET", "foo", "bar"]
static string[] ParseCommand(string request)
{
    string[] parts = request.Split("\r\n");
    int count = int.Parse(parts[0].AsSpan(1));

    var args = new string[count];
    for (int i = 0; i < count; i++)
        args[i] = parts[2 + 2 * i];
    return args;
}

static string HandleCommand(string[] args, Dictionary<string, CacheEntry> cache) =>
    args[0].ToUpperInvariant() switch
    {
        "PING" => SimpleString("PONG"),
        "ECHO" => BulkString(args[1]),
        "SET" => Set(args, cache),
        "GET" => Get(args[1], cache),
        _ => Error($"unknown command '{args[0]}'"),
    };

// SET key value [EX seconds | PX milliseconds]
static string Set(string[] args, Dictionary<string, CacheEntry> cache)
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

    cache[args[1]] = new CacheEntry(args[2], expiresAt);
    return SimpleString("OK");
}

static string Get(string key, Dictionary<string, CacheEntry> cache)
{
    if (cache.TryGetValue(key, out var entry)
        && (entry.ExpiresAt is null || NowMs() <= entry.ExpiresAt))
    {
        return BulkString(entry.Value);
    }

    cache.Remove(key);
    return NullBulkString();
}

static void SendResponse(Socket socket, string response)
{
    Console.WriteLine($"-> {response.Replace("\r\n", "\\r\\n")}");
    socket.Send(Encoding.UTF8.GetBytes(response));
}

// RESP encoding, all in one place
static string SimpleString(string value) => $"+{value}\r\n";
static string BulkString(string value) => $"${Encoding.UTF8.GetByteCount(value)}\r\n{value}\r\n";
static string NullBulkString() => "$-1\r\n";
static string Error(string message) => $"-ERR {message}\r\n";

static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

record struct CacheEntry(string Value, long? ExpiresAt);