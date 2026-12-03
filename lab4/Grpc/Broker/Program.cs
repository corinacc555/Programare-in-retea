using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace MessageBroker;

// dotnet run --project Grpc/Broker -- <port>
// Pornit din folderul lab4: acolo sunt tokens.txt, folderul data si broker.log.
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], out int port) || port < 1 || port > 65535)
        {
            Console.WriteLine("Usage: dotnet run --project Grpc/Broker -- <port>");
            return 1;
        }

        Broker broker = new Broker("data", "tokens.txt");

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);   // avem logul nostru; ascundem mesajele ASP.NET
        builder.Services.AddGrpc();
        builder.Services.AddSingleton(broker);               // acelasi Broker pentru toate apelurile
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            // toate adresele, HTTP/2 fara TLS (clientii folosesc http://)
            kestrel.ListenAnyIP(port, listen => listen.Protocols = HttpProtocols.Http2);
        });

        WebApplication app = builder.Build();
        app.MapGrpcService<BrokerService>();
        Console.WriteLine($"gRPC broker listening on port {port} (all addresses)");
        app.Run();
        return 0;
    }
}
