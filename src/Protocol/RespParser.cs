static class RespParser
{
    public static string[] ParseCommand(string request)
    {
        string[] parts = request.Split("\r\n");
        int count = int.Parse(parts[0].AsSpan(1));

        var args = new string[count];
        for (int i = 0; i < count; i++)
            args[i] = parts[2 + 2 * i];
        return args;
    }
}