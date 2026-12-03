using System.Net;
using System.Text.Json;

namespace MessageBroker;

// Ce trimite publisherul in body: {"sender":"teacher","body":"Lab 3 grades are online"}
public record PublishRequest(string? Sender, string? Body);

// API-ul REST (Tabelul 2):
//   POST /topics/{topic}/messages  -> 202 Accepted + mesajul
//   GET  /topics/{topic}/stream    -> 200 OK, raspuns care ramane deschis
//   GET  /topics                   -> 200 OK, topicurile si cate mesaje au
public class Api
{
    const int MaxRequestBytes = 16 * 1024;

    readonly Broker broker;

    public Api(Broker broker)
    {
        this.broker = broker;
    }

    // Apelata pe un thread din thread pool pentru fiecare request.
    public void Handle(HttpListenerContext context)
    {
        string client = context.Request.RemoteEndPoint.ToString();
        try
        {
            Route(context, client);
        }
        catch (Exception e)
        {
            // un request nu are voie sa opreasca brokerul: raspundem cu 500 si scriem in log
            Log.Write(client, "request", "", 0, "500 " + e.Message);
            try
            {
                SendJson(context.Response, 500, new { error = "internal error" });
            }
            catch (Exception)
            {
                // clientul a plecat deja
            }
        }
    }

    void Route(HttpListenerContext context, string client)
    {
        string method = context.Request.HttpMethod;
        string[] path = context.Request.Url!.AbsolutePath.Trim('/').Split('/');

        if (path.Length == 1 && path[0] == "topics" && method == "GET")
        {
            ListTopics(context, client);
        }
        else if (path.Length == 3 && path[0] == "topics" && path[2] == "messages" && method == "POST")
        {
            Publish(context, client, path[1]);
        }
        else if (path.Length == 3 && path[0] == "topics" && path[2] == "stream" && method == "GET")
        {
            Subscribe(context, client, path[1]);
        }
        else
        {
            Fail(context, client, method + " " + context.Request.Url.AbsolutePath, "", 404, "not found");
        }
    }

    void Publish(HttpListenerContext context, string client, string topic)
    {
        string? error = Rules.CheckTopic(topic);
        if (error != null)
        {
            Fail(context, client, "publish", topic, 400, error);
            return;
        }

        // Task 3: tokenul din header-ul Authorization: Bearer <token>
        Access access = broker.Tokens.Check(context.Request.Headers["Authorization"], topic, out string publisher);
        if (access == Access.Unknown)
        {
            context.Response.AddHeader("WWW-Authenticate", "Bearer");
            Fail(context, client, "publish", topic, 401, "missing or unknown token");
            return;
        }
        if (access == Access.Forbidden)
        {
            Fail(context, client, "publish", topic, 403, publisher + " may not publish to " + topic);
            return;
        }

        PublishRequest? request = ReadBody(context.Request, out error);
        error ??= Rules.CheckMessage(request?.Sender, request?.Body);
        if (error != null)
        {
            Fail(context, client, "publish", topic, 400, error);
            return;
        }

        // raspundem imediat; livrarea se face in fundal
        Message message = broker.Publish(topic, request!.Sender!, request.Body!);
        SendJson(context.Response, 202, message);
        Log.Write(client, "publish", topic, message.Id, "202 accepted, token of " + publisher);
    }

    void Subscribe(HttpListenerContext context, string client, string topic)
    {
        string? error = Rules.CheckTopic(topic);
        if (error != null)
        {
            Fail(context, client, "subscribe", topic, 400, error);
            return;
        }

        // Raspunsul nu se inchide: thread-ul de livrare scrie in el fiecare mesaj nou, pe cate o linie.
        HttpSubscriber subscriber = new HttpSubscriber(client, topic, context.Response);
        broker.Subscribe(subscriber);
        Log.Write(client, "subscribe", topic, 0, "200 stream open");
    }

    void ListTopics(HttpListenerContext context, string client)
    {
        var topics = broker.Sizes()
            .OrderBy(t => t.Key)
            .Select(t => new { topic = t.Key, size = t.Value });
        SendJson(context.Response, 200, topics);
        Log.Write(client, "topics", "", 0, "200 ok");
    }

    // ---- ajutatoare ----

    // Citeste JSON-ul din body. Intoarce null si eroarea daca body-ul e prea mare sau nu e JSON.
    static PublishRequest? ReadBody(HttpListenerRequest request, out string? error)
    {
        error = null;
        if (request.ContentLength64 > MaxRequestBytes)
        {
            error = "body larger than " + MaxRequestBytes + " bytes";
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<PublishRequest>(request.InputStream, Json.Options);
        }
        catch (JsonException)
        {
            error = "body must be JSON with the fields sender and body";
            return null;
        }
    }

    static void Fail(HttpListenerContext context, string client, string action, string topic, int status, string error)
    {
        SendJson(context.Response, status, new { error });
        Log.Write(client, action, topic, 0, status + " " + error);
    }

    static void SendJson(HttpListenerResponse response, int status, object value)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value, Json.Options);
        response.StatusCode = status;
        response.ContentType = "application/json; charset=utf-8";
        response.ContentLength64 = bytes.Length;
        response.OutputStream.Write(bytes);
        response.Close();
    }
}
