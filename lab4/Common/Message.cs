using System.Text.Json;

namespace MessageBroker;

// Un mesaj, asa cum il tine brokerul si cum il trimite in JSON:
// {"id":17,"topic":"grades","sender":"teacher","body":"...","time":"2026-12-03T10:15:00+02:00"}
public class Message
{
    public long Id { get; set; }
    public string Topic { get; set; } = "";
    public string Sender { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTimeOffset Time { get; set; }

    // cum il afiseaza subscriberul: [grades] teacher: Lab 3 grades are online
    public override string ToString() => $"[{Topic}] {Sender}: {Body}";
}

// Aceleasi setari JSON peste tot: camelCase (id, topic, sender...) si fara diferente de litere la citire.
public static class Json
{
    public static readonly JsonSerializerOptions Options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
}
