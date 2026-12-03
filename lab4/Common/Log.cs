namespace MessageBroker;

// O linie pentru fiecare request si fiecare livrare: ora, clientul, ce a cerut, topicul, id-ul, rezultatul.
// Scrisa pe ecran si in broker.log. O folosesc mai multe thread-uri deodata -> lock.
public static class Log
{
    const string FileName = "broker.log";
    static readonly object sync = new object();

    public static void Write(string client, string action, string topic, long id, string result)
    {
        string idText = id > 0 ? "#" + id : "-";
        string line = $"{DateTime.Now:HH:mm:ss.fff} {client,-22} {action,-10} {Dash(topic),-12} {idText,-6} {result}";
        lock (sync)
        {
            Console.WriteLine(line);
            File.AppendAllText(FileName, line + Environment.NewLine);
        }
    }

    static string Dash(string text) => text == "" ? "-" : text;
}
