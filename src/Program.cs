using System.Net;
using System.Net.Sockets;
using System.Text;

Console.WriteLine("Logs from your program will appear here!");

TcpListener server = new TcpListener(IPAddress.Any, 6379);
server.Start();

while (true)
{
    Socket client = server.AcceptSocket();

    // var buffer = new byte[1024];
    // int read = client.Receive(buffer);

    // string text = Encoding.UTF8.GetString(buffer, 0, read);
    client.Send(Encoding.UTF8.GetBytes("+PONG\r\n"));
}
