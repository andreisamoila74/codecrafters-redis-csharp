using System.Text;

static class Resp
{
    public static string SimpleString(string value) => $"+{value}\r\n";

    public static string BulkString(string value) =>
        $"${Encoding.UTF8.GetByteCount(value)}\r\n{value}\r\n";

    public static string NullBulkString() => "$-1\r\n";

    public static string Integer(long value) => $":{value}\r\n";

    public static string Array(IReadOnlyCollection<string> items)
    {
        var sb = new StringBuilder();
        sb.Append('*').Append(items.Count).Append("\r\n");
        foreach (string item in items)
            sb.Append(BulkString(item));
        return sb.ToString();
    }

    public static string NullArray() => "*-1\r\n";

    public static string Error(string message) => $"-ERR {message}\r\n";

    public static string WrongType() =>
        "-WRONGTYPE Operation against a key holding the wrong kind of value\r\n";
}