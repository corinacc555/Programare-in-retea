using System.Net;

namespace MessageBroker;

// Primeste request-urile HTTP si le da mai departe la Api, fiecare pe un thread din thread pool,
// ca un request lent sa nu le astepte pe celelalte.
public class HttpServer
{
    readonly int port;
    readonly Api api;

    public HttpServer(int port, Api api)
    {
        this.port = port;
        this.api = api;
    }

    public void Run()
    {
        HttpListener listener = Start();
        while (true)
        {
            HttpListenerContext context;
            try
            {
                context = listener.GetContext();   // asteapta urmatorul request
            }
            catch (HttpListenerException e)
            {
                Log.Write("broker", "accept", "", 0, "failed: " + e.Message);
                continue;
            }
            ThreadPool.QueueUserWorkItem(_ => api.Handle(context));
        }
    }

    HttpListener Start()
    {
        // "+" = toate adresele, ca sa mearga si de pe alt calculator.
        // Pe Windows asta cere administrator sau, o singura data:
        //   netsh http add urlacl url=http://+:<port>/ user=Everyone
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add($"http://+:{port}/");
        try
        {
            listener.Start();
            Console.WriteLine($"Broker listening on http://+:{port}/ (all addresses)");
            return listener;
        }
        catch (HttpListenerException)
        {
            // Fara drepturi: merge doar de pe acest calculator.
            listener = new HttpListener();
            listener.Prefixes.Add($"http://localhost:{port}/");
            listener.Start();
            Console.WriteLine($"Broker listening on http://localhost:{port}/ only (see README for other computers)");
            return listener;
        }
    }
}
