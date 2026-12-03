namespace MessageBroker;

public static class Address
{
    // "localhost:5000" -> "http://localhost:5000"; o adresa care are deja http:// ramane la fel
    public static string ToUrl(string address) => address.Contains("://") ? address : "http://" + address;
}
