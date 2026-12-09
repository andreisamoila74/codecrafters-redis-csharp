interface ICommand
{
    string Name { get; }
    string Execute(string[] args, RedisCache cache);
}