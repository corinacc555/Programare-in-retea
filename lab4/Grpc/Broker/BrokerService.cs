using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace MessageBroker;

// Cele trei apeluri din broker.proto. Ca in Partea 1, doar traduc apelurile catre Broker.
// ASP.NET creeaza un BrokerService nou la fiecare apel; Broker-ul e acelasi (singleton).
public class BrokerService : Rpc.Broker.BrokerBase
{
    readonly Broker broker;

    public BrokerService(Broker broker)
    {
        this.broker = broker;
    }

    public override Task<Rpc.PublishReply> Publish(Rpc.PublishRequest request, ServerCallContext context)
    {
        string client = context.Peer;   // ex. ipv4:192.168.1.5:53012
        string topic = request.Topic;

        string? error = Rules.CheckTopic(topic);
        if (error != null)
        {
            throw Fail(client, "publish", topic, StatusCode.InvalidArgument, error);
        }

        // Task 3: tokenul vine in metadata, echivalentul header-elor HTTP
        Access access = broker.Tokens.Check(context.RequestHeaders.GetValue("authorization"), topic, out string publisher);
        if (access == Access.Unknown)
        {
            throw Fail(client, "publish", topic, StatusCode.Unauthenticated, "missing or unknown token");
        }
        if (access == Access.Forbidden)
        {
            throw Fail(client, "publish", topic, StatusCode.PermissionDenied, publisher + " may not publish to " + topic);
        }

        error = Rules.CheckMessage(request.Sender, request.Body);
        if (error != null)
        {
            throw Fail(client, "publish", topic, StatusCode.InvalidArgument, error);
        }

        Message message;
        try
        {
            message = broker.Publish(topic, request.Sender, request.Body);
        }
        catch (IOException e)
        {
            throw Fail(client, "publish", topic, StatusCode.Internal, "cannot save the message: " + e.Message);
        }
        Log.Write(client, "publish", topic, message.Id, "OK, token of " + publisher);
        return Task.FromResult(new Rpc.PublishReply { Id = message.Id, Time = Timestamp.FromDateTimeOffset(message.Time) });
    }

    public override async Task Subscribe(Rpc.SubscribeRequest request, IServerStreamWriter<Rpc.Message> stream, ServerCallContext context)
    {
        string client = context.Peer;
        string? error = Rules.CheckTopic(request.Topic);
        if (error != null)
        {
            throw Fail(client, "subscribe", request.Topic, StatusCode.InvalidArgument, error);
        }

        // antetele pleaca acum, ca subscriberul sa afle imediat ca e abonat
        await context.WriteResponseHeadersAsync(new Metadata { { "subscribed", request.Topic } });

        GrpcSubscriber subscriber = new GrpcSubscriber(client, request.Topic, stream);
        broker.Subscribe(subscriber);
        Log.Write(client, "subscribe", request.Topic, 0, "OK, stream open");

        // Stream-ul ramane deschis cat timp metoda nu se termina. Asteptam pana pleaca clientul
        // (atunci gRPC anuleaza CancellationToken); intre timp scrie doar thread-ul de livrare.
        try
        {
            await Task.Delay(Timeout.Infinite, context.CancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        broker.Unsubscribe(subscriber);
        Log.Write(client, "subscribe", request.Topic, 0, "stream closed");
    }

    public override Task<Rpc.ListTopicsReply> ListTopics(Rpc.ListTopicsRequest request, ServerCallContext context)
    {
        Rpc.ListTopicsReply reply = new Rpc.ListTopicsReply();
        foreach (var topic in broker.Sizes().OrderBy(t => t.Key))
        {
            reply.Topics.Add(new Rpc.TopicSize { Topic = topic.Key, Size = topic.Value });
        }
        Log.Write(context.Peer, "topics", "", 0, "OK");
        return Task.FromResult(reply);
    }

    // Scrie eroarea in log si o intoarce ca exceptie gRPC; clientul o primeste cu acelasi cod.
    static RpcException Fail(string client, string action, string topic, StatusCode code, string error)
    {
        Log.Write(client, action, topic, 0, code + " " + error);
        return new RpcException(new Status(code, error));
    }
}
