using System.Text.Json;

namespace MessageBroker;

// dotnet run --project Http/Subscriber -- <broker> <topic>
// Afiseaza fiecare mesaj nou al topicului, imediat ce vine.
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.WriteLine("Usage: dotnet run --project Http/Subscriber -- <broker> <topic>");
            Console.WriteLine("  example: dotnet run --project Http/Subscriber -- localhost:5000 grades");
            return 1;
        }
        string topic = args[1];

        // Timeout infinit: raspunsul ramane deschis cat timp suntem abonati.
        HttpClient http = new HttpClient { BaseAddress = new Uri(Address.ToUrl(args[0])), Timeout = Timeout.InfiniteTimeSpan };

        // Daca brokerul cade sau e repornit (Task 2), ne abonam din nou peste 3 secunde.
        while (true)
        {
            try
            {
                bool keepTrying = await ReadStream(http, topic);
                if (!keepTrying)
                {
                    return 1;
                }
                Console.WriteLine("The broker closed the stream.");
            }
            catch (Exception e) when (e is HttpRequestException || e is IOException || e is JsonException)
            {
                Console.WriteLine("Broker unreachable: " + e.Message);
            }
            Console.WriteLine("Trying again in 3 s...");
            await Task.Delay(3000);
        }
    }

    // Intoarce false daca brokerul refuza abonarea (ex. topic invalid): n-are rost sa incercam iar.
    static async Task<bool> ReadStream(HttpClient http, string topic)
    {
        // ResponseHeadersRead: nu asteptam tot raspunsul (nu se termina niciodata), citim pe masura ce vine
        using HttpResponseMessage response = await http.GetAsync($"topics/{topic}/stream", HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"{(int)response.StatusCode} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            return false;
        }
        Console.WriteLine($"Subscribed to '{topic}'. Waiting for messages (Ctrl+C to quit)...");

        using StreamReader reader = new StreamReader(await response.Content.ReadAsStreamAsync());
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (line == "")
            {
                continue;   // prima linie, goala: brokerul doar ne-a confirmat abonarea
            }
            Message? message = JsonSerializer.Deserialize<Message>(line, Json.Options);
            Console.WriteLine(message);
        }
        return true;
    }
}
