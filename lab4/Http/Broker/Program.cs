namespace MessageBroker;

// dotnet run --project Http/Broker -- <port>
// Pornit din folderul lab4: acolo sunt tokens.txt, folderul data si broker.log.
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], out int port) || port < 1 || port > 65535)
        {
            Console.WriteLine("Usage: dotnet run --project Http/Broker -- <port>");
            return 1;
        }

        Broker broker = new Broker("data", "tokens.txt");
        Api api = new Api(broker);
        new HttpServer(port, api).Run();
        return 0;
    }
}
