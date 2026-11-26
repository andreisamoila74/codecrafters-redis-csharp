using System.Net;
using System.Net.Sockets;
using System.Text;

Console.WriteLine("Logs from your program will appear here!");

TcpListener server = new TcpListener(IPAddress.Any, 6379);
server.Start();

var redisCache = new Dictionary<string, string>();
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
                ParseCommand(socket, request);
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

void ParseCommand(Socket socket, string request)
{
    string[] parts = request.Split("\r\n");
    string command = parts[2].ToUpperInvariant();

    if (command == "PING")
    {
        SendResponse(socket, "+PONG\r\n");
    }
    else if (command == "ECHO")
    {
        SendResponse(socket, $"{parts[3]}\r\n{parts[4]}\r\n");
    }
    else if (command == "SET")
    {
        string key = parts[4];
        string value = parts[6];
        redisCache[key] = value;
        SendResponse(socket, "+OK\r\n");
    }
    else if (command == "GET")
    {
        string key = parts[4];
        if (redisCache.TryGetValue(key, out string value))
        {
            SendResponse(socket, $"${value.Length}\r\n{value}\r\n");
        }
        else
        {
            SendResponse(socket, "$-1\r\n");
        }
    }
}

// static void SendResponse(Socket socket, string response) => socket.Send(Encoding.UTF8.GetBytes(response));

static void SendResponse(Socket socket, string response)
{
    Console.WriteLine($"-> {response.Replace("\r\n", "\\r\\n")}");
    socket.Send(Encoding.UTF8.GetBytes(response));
}