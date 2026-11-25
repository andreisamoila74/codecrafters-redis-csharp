using System.Net;
using System.Net.Sockets;
using System.Text;

Console.WriteLine("Logs from your program will appear here!");

TcpListener server = new TcpListener(IPAddress.Any, 6379);
server.Start();

while (true)
{
    Socket client = server.AcceptSocket();
    var buffer = new byte[1024];

    while (true)
    {
        int bytesRead = client.Receive(buffer);
        if (bytesRead == 0)
            break;
        client.Send(Encoding.UTF8.GetBytes("+PONG\r\n"));
    }
}
