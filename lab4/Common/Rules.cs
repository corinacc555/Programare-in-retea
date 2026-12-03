using System.Text.RegularExpressions;

namespace MessageBroker;

// Ce accepta brokerul. Fiecare functie intoarce null daca e bine, sau motivul refuzului.
public static class Rules
{
    public const int MaxSender = 50;
    public const int MaxBody = 1000;

    // Numele topicului ajunge in URL si in numele fisierului de pe disc,
    // deci doar litere mici, cifre, _ si - (fara "..", "/" si altele periculoase).
    public static string? CheckTopic(string topic)
    {
        if (!Regex.IsMatch(topic, "^[a-z0-9_-]{1,30}$"))
        {
            return "topic must be 1-30 characters: a-z, 0-9, _ or -";
        }
        return null;
    }

    public static string? CheckMessage(string? sender, string? body)
    {
        if (string.IsNullOrWhiteSpace(sender) || sender.Length > MaxSender)
        {
            return "sender must have 1-" + MaxSender + " characters";
        }
        if (string.IsNullOrWhiteSpace(body) || body.Length > MaxBody)
        {
            return "body must have 1-" + MaxBody + " characters";
        }
        return null;
    }
}
