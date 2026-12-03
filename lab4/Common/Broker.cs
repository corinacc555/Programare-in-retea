namespace MessageBroker;

// Ce face brokerul, indiferent daca vorbeste HTTP (Partea 1) sau gRPC (Partea 2).
// Cele doua servere doar traduc request-urile lor in apeluri catre aceasta clasa.
public class Broker
{
    public readonly Tokens Tokens;
    readonly MessageStore store;
    readonly Delivery delivery = new Delivery();
    readonly object publishLock = new object();

    public Broker(string dataFolder, string tokensFile)
    {
        store = new MessageStore(dataFolder);
        Tokens = new Tokens(tokensFile);
        delivery.Start();
    }

    // Da id-ul, salveaza, pune in coada si se intoarce imediat (nu asteapta subscriberii).
    public Message Publish(string topic, string sender, string body)
    {
        // Id-ul si locul in coada se dau impreuna, sub acelasi lock.
        // Altfel doi publisheri ar putea lua #5 si #6, dar #6 sa intre primul in coada.
        lock (publishLock)
        {
            Message message = store.Add(topic, sender, body);
            delivery.Enqueue(message);
            return message;
        }
    }

    public void Subscribe(ISubscriber subscriber) => delivery.Subscribe(subscriber);

    public void Unsubscribe(ISubscriber subscriber) => delivery.Unsubscribe(subscriber);

    public Dictionary<string, int> Sizes() => store.Sizes();
}
