using Grpc.Core;
using Grpc.Net.Client;
using Rpc;

namespace MessageBroker;

// dotnet run --project Grpc/Subscriber -- <broker> <topic>
// Afiseaza fiecare mesaj nou al topicului, imediat ce vine.
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.WriteLine("Usage: dotnet run --project Grpc/Subscriber -- <broker> <topic>");
            Console.WriteLine("  example: dotnet run --project Grpc/Subscriber -- localhost:6000 grades");
            return 1;
        }
        string topic = args[1];

        using GrpcChannel channel = GrpcChannel.ForAddress(Address.ToUrl(args[0]));
        Broker.BrokerClient broker = new Broker.BrokerClient(channel);

        // Daca brokerul cade sau e repornit (Task 2), ne abonam din nou peste 3 secunde.
        while (true)
        {
            try
            {
                await ReadStream(broker, topic);
                Console.WriteLine("The broker closed the stream.");
            }
            catch (RpcException e) when (e.StatusCode == StatusCode.InvalidArgument)
            {
                Console.WriteLine($"{e.StatusCode}: {e.Status.Detail}");
                return 1;   // topic invalid: n-are rost sa incercam iar
            }
            catch (RpcException e)
            {
                Console.WriteLine($"Broker unreachable: {e.StatusCode} {e.Status.Detail}");
            }
            Console.WriteLine("Trying again in 3 s...");
            await Task.Delay(3000);
        }
    }

    static async Task ReadStream(Broker.BrokerClient broker, string topic)
    {
        using AsyncServerStreamingCall<Message> call = broker.Subscribe(new SubscribeRequest { Topic = topic });
        // Brokerul trimite antetul "subscribed" imediat ce ne-a abonat.
        // Daca a refuzat (ex. topic invalid), antetul lipseste si eroarea vine la citirea stream-ului.
        Metadata headers = await call.ResponseHeadersAsync;
        if (headers.GetValue("subscribed") != null)
        {
            Console.WriteLine($"Subscribed to '{topic}'. Waiting for messages (Ctrl+C to quit)...");
        }

        // fiecare mesaj din stream, pe masura ce vine; bucla se termina cand brokerul inchide stream-ul
        await foreach (Message message in call.ResponseStream.ReadAllAsync())
        {
            Console.WriteLine($"[{message.Topic}] {message.Sender}: {message.Body}");
        }
    }
}
