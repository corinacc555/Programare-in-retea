using Grpc.Core;
using Grpc.Net.Client;
using Rpc;

namespace MessageBroker;

// dotnet run --project Grpc/Publisher -- <broker> <topic> <name> [token]
// Publica fiecare linie scrisa. "/topics" arata topicurile si cate mesaje au.
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length < 3 || args.Length > 4)
        {
            Console.WriteLine("Usage: dotnet run --project Grpc/Publisher -- <broker> <topic> <name> [token]");
            Console.WriteLine("  example: dotnet run --project Grpc/Publisher -- localhost:6000 grades teacher t-teacher");
            return 1;
        }
        string topic = args[1];
        string name = args[2];

        using GrpcChannel channel = GrpcChannel.ForAddress(Address.ToUrl(args[0]));
        Broker.BrokerClient broker = new Broker.BrokerClient(channel);

        // Task 3: tokenul merge in metadata fiecarui apel Publish
        Metadata headers = new Metadata();
        if (args.Length == 4)
        {
            headers.Add("authorization", "Bearer " + args[3]);
        }

        Console.WriteLine($"Publishing to '{topic}' as {name}. Type a message and press Enter (/topics, Ctrl+Z to quit).");
        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            if (line.Trim() == "")
            {
                continue;
            }
            try
            {
                if (line.Trim() == "/topics")
                {
                    ListTopicsReply reply = await broker.ListTopicsAsync(new ListTopicsRequest());
                    Console.WriteLine("  " + string.Join(", ", reply.Topics.Select(t => t.Topic + "=" + t.Size)));
                }
                else
                {
                    PublishRequest request = new PublishRequest { Topic = topic, Sender = name, Body = line };
                    PublishReply reply = await broker.PublishAsync(request, headers);
                    Console.WriteLine($"  published #{reply.Id}");
                }
            }
            catch (RpcException e)
            {
                // Unauthenticated, PermissionDenied, InvalidArgument, Unavailable (brokerul nu merge)...
                Console.WriteLine($"  {e.StatusCode}: {e.Status.Detail}");
            }
        }
        return 0;
    }
}
