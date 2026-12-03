using System.Net;
using System.Text;
using System.Text.Json;

namespace MessageBroker;

// Un subscriber HTTP: raspunsul la GET /topics/{topic}/stream, tinut deschis.
// Fiecare mesaj e o linie JSON (formatul NDJSON), trimisa cu chunked transfer encoding.
public class HttpSubscriber : ISubscriber
{
    readonly HttpListenerResponse response;

    public string Client { get; }
    public string Topic { get; }

    public HttpSubscriber(string client, string topic, HttpListenerResponse response)
    {
        Client = client;
        Topic = topic;
        this.response = response;

        response.StatusCode = 200;
        response.ContentType = "application/x-ndjson; charset=utf-8";
        response.SendChunked = true;   // nu stim de la inceput cat de lung va fi raspunsul
        // HttpListener trimite antetele abia la prima scriere. Trimitem o linie goala,
        // ca subscriberul sa afle imediat ca e abonat (o linie goala nu e un mesaj, o ignora).
        WriteLine("");
    }

    // Apelata doar de thread-ul de livrare, deci doua scrieri nu se pot amesteca.
    public bool Send(Message message)
    {
        try
        {
            WriteLine(JsonSerializer.Serialize(message, Json.Options));
            return true;
        }
        catch (Exception e) when (e is HttpListenerException || e is IOException || e is ObjectDisposedException)
        {
            // conexiunea s-a inchis: nu mai putem scrie
            response.Abort();
            return false;
        }
    }

    void WriteLine(string line)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
        response.OutputStream.Write(bytes);
        response.OutputStream.Flush();   // trimite acum, nu cand se umple bufferul
    }
}
