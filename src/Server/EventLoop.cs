using System.Net;
using System.Net.Sockets;
using System.Text;

sealed class EventLoop(int port, IReadOnlyDictionary<string, ICommand> commands, RedisCache cache)
{
    private readonly List<Socket> _clients = [];
    private readonly byte[] _buffer = new byte[1024];

    public void Run()
    {
        var server = new TcpListener(IPAddress.Any, port);
        server.Start();

        while (true)
        {
            var ready = new List<Socket>(_clients) { server.Server };
            Socket.Select(ready, null, null, -1);

            foreach (Socket socket in ready)
            {
                if (socket == server.Server)
                    _clients.Add(server.AcceptSocket());
                else
                    HandleClient(socket);
            }
        }
    }

    private void HandleClient(Socket socket)
    {
        int bytesRead;
        try
        {
            bytesRead = socket.Receive(_buffer);
            if (bytesRead > 0)
            {
                string request = Encoding.UTF8.GetString(_buffer, 0, bytesRead);
                string response = Execute(RespParser.ParseCommand(request));
                Console.WriteLine($"-> {response.Replace("\r\n", "\\r\\n")}");
                socket.Send(Encoding.UTF8.GetBytes(response));
            }
        }
        catch (SocketException)
        {
            bytesRead = 0;
        }

        if (bytesRead == 0)
        {
            _clients.Remove(socket);
            socket.Close();
        }
    }

    private string Execute(string[] args) =>
        commands.TryGetValue(args[0], out var command)
            ? command.Execute(args, cache)
            : Resp.Error($"unknown command '{args[0]}'");
}