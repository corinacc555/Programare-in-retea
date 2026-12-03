using System.Text.Json;

namespace MessageBroker;

// Mesajele tuturor topicurilor: in memorie si pe disc (Task 2).
// Fiecare topic are fisierul lui: data/<topic>.json, cu toate mesajele lui.
// Il folosesc toate request-urile deodata, deci totul e sub lock.
public class MessageStore
{
    readonly string folder;
    readonly Dictionary<string, List<Message>> topics = new Dictionary<string, List<Message>>();
    readonly object sync = new object();

    public MessageStore(string folder)
    {
        this.folder = folder;
        Directory.CreateDirectory(folder);
        Load();
    }

    // Da mesajului urmatorul id al topicului si ora, il pastreaza si il salveaza.
    public Message Add(string topic, string sender, string body)
    {
        lock (sync)
        {
            if (!topics.TryGetValue(topic, out List<Message>? messages))
            {
                messages = new List<Message>();
                topics[topic] = messages;
            }
            // id-urile incep de la 1 in fiecare topic; dupa restart continua de la ultimul de pe disc
            long id = messages.Count == 0 ? 1 : messages[^1].Id + 1;
            Message message = new Message { Id = id, Topic = topic, Sender = sender, Body = body, Time = DateTimeOffset.Now };
            messages.Add(message);
            Save(topic, messages);
            return message;
        }
    }

    // topic -> cate mesaje are
    public Dictionary<string, int> Sizes()
    {
        lock (sync)
        {
            return topics.ToDictionary(t => t.Key, t => t.Value.Count);
        }
    }

    // Scrie intai intr-un fisier temporar, apoi il pune in locul celui vechi.
    // Daca brokerul e omorat in timpul scrierii, se strica doar .tmp; fisierul vechi ramane intreg.
    void Save(string topic, List<Message> messages)
    {
        string path = PathOf(topic);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(messages, Json.Options));
        File.Move(temporary, path, overwrite: true);   // inlocuirea e atomica
    }

    void Load()
    {
        foreach (string path in Directory.GetFiles(folder, "*.json"))
        {
            string topic = Path.GetFileNameWithoutExtension(path);
            List<Message>? messages = JsonSerializer.Deserialize<List<Message>>(File.ReadAllText(path), Json.Options);
            if (Rules.CheckTopic(topic) == null && messages != null)
            {
                topics[topic] = messages;
            }
        }
    }

    string PathOf(string topic) => Path.Combine(folder, topic + ".json");
}
