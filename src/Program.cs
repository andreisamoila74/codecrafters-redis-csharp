using System.Net;
using System.Net.Sockets;
using System.Text;

Console.WriteLine("Logs from your program will appear here!");

TcpListener server = new TcpListener(IPAddress.Any, 6379);
server.Start();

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
                string[] parts = request.Split("\r\n");
                string command = parts[2].ToUpperInvariant();

                string response = "";
                if (command == "PING")
                    response = "+PONG\r\n";
                else if (command == "ECHO")
                    response = $"{parts[3]}\r\n{parts[4]}\r\n";

                socket.Send(Encoding.UTF8.GetBytes(response));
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