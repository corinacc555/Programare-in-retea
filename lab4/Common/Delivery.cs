using System.Collections.Concurrent;

namespace MessageBroker;

// Un subscriber deschis. HTTP si gRPC il implementeaza fiecare in felul lui.
public interface ISubscriber
{
    string Client { get; }   // adresa lui, pentru log
    string Topic { get; }

    // Trimite mesajul. Intoarce false daca subscriberul nu mai exista.
    bool Send(Message message);
}

// Producator-consumator: request-urile de publish pun mesaje in coada (producatorii),
// iar un singur thread in fundal le scoate, in ordine, si le trimite subscriberilor (consumatorul).
public class Delivery
{
    readonly BlockingCollection<Message> queue = new BlockingCollection<Message>();
    readonly List<ISubscriber> subscribers = new List<ISubscriber>();
    readonly object sync = new object();   // lista e schimbata de request-uri si citita de thread-ul de livrare

    public void Start()
    {
        Thread thread = new Thread(Run);
        thread.IsBackground = true;
        thread.Start();
    }

    public void Enqueue(Message message) => queue.Add(message);

    public void Subscribe(ISubscriber subscriber)
    {
        lock (sync)
        {
            subscribers.Add(subscriber);
        }
    }

    public void Unsubscribe(ISubscriber subscriber)
    {
        lock (sync)
        {
            subscribers.Remove(subscriber);
        }
    }

    void Run()
    {
        // GetConsumingEnumerable asteapta (fara sa consume procesor) cand coada e goala
        foreach (Message message in queue.GetConsumingEnumerable())
        {
            DeliverToAll(message);
        }
    }

    void DeliverToAll(Message message)
    {
        // copie a listei: trimitem fara lock, ca un subscriber lent sa nu blocheze Subscribe
        List<ISubscriber> receivers;
        lock (sync)
        {
            receivers = subscribers.Where(s => s.Topic == message.Topic).ToList();
        }

        foreach (ISubscriber subscriber in receivers)
        {
            if (subscriber.Send(message))
            {
                Log.Write(subscriber.Client, "deliver", message.Topic, message.Id, "ok");
            }
            else
            {
                // a plecat: il uitam, iar ceilalti primesc mai departe
                Unsubscribe(subscriber);
                Log.Write(subscriber.Client, "deliver", message.Topic, message.Id, "subscriber gone, removed");
            }
        }
    }
}
