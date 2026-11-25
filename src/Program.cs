using System.Net;
using System.Net.Sockets;
using System.Text;

// You can use print statements as follows for debugging, they'll be visible when running tests.
Console.WriteLine("Logs from your program will appear here!");

// Uncomment the code below to pass the first stage
TcpListener server = new TcpListener(IPAddress.Any, 6379);
server.Start();
server.AcceptSocket(); // wait for client

while (true)
{
    TcpClient client = await server.AcceptTcpClientAsync();
    _ = HandleClientAsync(client);
}

static async Task HandleClientAsync(TcpClient client)
{
    using (client)
    {
        try
        {
            NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

            while (await ReadCommandAsync(reader) is { } command)
            {
                // string response = command[0].ToUpperInvariant() switch
                // {
                //     "PING" => "+PONG\r\n",
                //     _ => $"-ERR unknown command '{command[0]}'\r\n",
                // };
                string response = "+PONG\r\n";
                await writer.WriteAsync(response);
            }
        }
        catch (IOException)
        {
            //
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Client error: {ex.Message}");
        }
    }
}

static async Task<string[]?> ReadCommandAsync(StreamReader reader)
{
    while (true)
    {
        string? header = await reader.ReadLineAsync();
        if (header is null) return null;
        if (header.Length == 0) continue;

        if (header[0] != '*')
            return header.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        int count = int.Parse(header.AsSpan(1));
        var parts = new string[count];
        for (int i = 0; i < count; i++)
        {
            _ = await reader.ReadLineAsync();
            parts[i] = await reader.ReadLineAsync() ?? throw new EndOfStreamException();
        }
        return parts;
    }
}