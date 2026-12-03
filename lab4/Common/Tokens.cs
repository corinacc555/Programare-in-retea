namespace MessageBroker;

public enum Access
{
    Allowed,
    Unknown,     // fara token sau token necunoscut -> 401 / Unauthenticated
    Forbidden    // token bun, dar nu are voie pe acest topic -> 403 / PermissionDenied
}

// Task 3: cine are voie sa publice. Fisierul are cate o linie pentru fiecare token:
//   <token> <publisher> <topic1,topic2,...>      (* = toate topicurile)
// Liniile goale si cele care incep cu # sunt ignorate.
public class Tokens
{
    record Entry(string Publisher, HashSet<string> Topics);

    readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

    public Tokens(string path)
    {
        // citit o singura data, la pornire; dupa aceea doar se citeste din dictionar, deci nu trebuie lock
        foreach (string line in File.ReadAllLines(path))
        {
            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3 && !parts[0].StartsWith('#'))
            {
                entries[parts[0]] = new Entry(parts[1], parts[2].Split(',').ToHashSet());
            }
        }
    }

    // authorization e valoarea header-ului (HTTP) sau a metadatei (gRPC): "Bearer <token>"
    public Access Check(string? authorization, string topic, out string publisher)
    {
        publisher = "";
        const string prefix = "Bearer ";
        if (authorization == null || !authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Access.Unknown;
        }
        string token = authorization.Substring(prefix.Length).Trim();
        if (!entries.TryGetValue(token, out Entry? entry))
        {
            return Access.Unknown;
        }
        publisher = entry.Publisher;
        if (!entry.Topics.Contains("*") && !entry.Topics.Contains(topic))
        {
            return Access.Forbidden;
        }
        return Access.Allowed;
    }
}
