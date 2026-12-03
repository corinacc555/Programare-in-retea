using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace MessageBroker;

// Un subscriber gRPC: stream-ul deschis de apelul Subscribe.
public class GrpcSubscriber : ISubscriber
{
    readonly IServerStreamWriter<Rpc.Message> stream;

    public string Client { get; }
    public string Topic { get; }

    public GrpcSubscriber(string client, string topic, IServerStreamWriter<Rpc.Message> stream)
    {
        Client = client;
        Topic = topic;
        this.stream = stream;
    }

    // Apelata doar de thread-ul de livrare. gRPC nu permite doua WriteAsync deodata pe acelasi stream,
    // dar aici e un singur thread care scrie, deci nu se poate intampla.
    public bool Send(Message message)
    {
        try
        {
            // thread-ul de livrare e al nostru (nu e din ASP.NET), deci poate astepta aici
            stream.WriteAsync(ToRpc(message)).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception)
        {
            // clientul a plecat sau apelul s-a terminat (RpcException, InvalidOperationException, IOException)
            return false;
        }
    }

    static Rpc.Message ToRpc(Message message) => new Rpc.Message
    {
        Id = message.Id,
        Topic = message.Topic,
        Sender = message.Sender,
        Body = message.Body,
        Time = Timestamp.FromDateTimeOffset(message.Time)
    };
}
