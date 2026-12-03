using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MessageBroker;

// dotnet run --project Http/Publisher -- <broker> <topic> <name> [token]
// Publica fiecare linie scrisa. "/topics" arata topicurile si cate mesaje au.
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length < 3 || args.Length > 4)
        {
            Console.WriteLine("Usage: dotnet run --project Http/Publisher -- <broker> <topic> <name> [token]");
            Console.WriteLine("  example: dotnet run --project Http/Publisher -- localhost:5000 grades teacher t-teacher");
            return 1;
        }
        string topic = args[1];
        string name = args[2];

        HttpClient http = new HttpClient { BaseAddress = new Uri(Address.ToUrl(args[0])) };
        if (args.Length == 4)
        {
            // Task 3: tokenul merge in fiecare request, in header-ul Authorization
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", args[3]);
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
                    await ShowTopics(http);
                }
                else
                {
                    await Publish(http, topic, name, line);
                }
            }
            catch (HttpRequestException e)
            {
                Console.WriteLine("Cannot reach the broker: " + e.Message);
            }
        }
        return 0;
    }

    static async Task Publish(HttpClient http, string topic, string name, string text)
    {
        HttpResponseMessage response = await http.PostAsJsonAsync($"topics/{topic}/messages", new { sender = name, body = text });
        if (response.StatusCode == HttpStatusCode.Accepted)
        {
            Message? message = await response.Content.ReadFromJsonAsync<Message>(Json.Options);
            Console.WriteLine($"  published #{message?.Id}");
        }
        else
        {
            // 400, 401, 403...: brokerul trimite motivul in {"error": "..."}
            Console.WriteLine($"  {(int)response.StatusCode} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }
    }

    static async Task ShowTopics(HttpClient http)
    {
        string topics = await http.GetStringAsync("topics");
        Console.WriteLine("  " + topics);
    }
}
