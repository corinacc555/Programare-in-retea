import json
import sys
import time
import urllib.error
import urllib.request

from address import to_url
from message import to_text

# python http_subscriber.py <broker> <topic>
# La fel ca Http/Subscriber din C#: afiseaza fiecare mesaj nou al topicului, imediat ce vine.


def main():
    args = sys.argv[1:]
    if len(args) != 2:
        print("Usage: python http_subscriber.py <broker> <topic>")
        print("  example: python http_subscriber.py localhost:5000 grades")
        return 1
    url, topic = to_url(args[0]), args[1]

    # Daca brokerul cade sau e repornit (Task 2), ne abonam din nou peste 3 secunde.
    try:
        while True:
            try:
                read_stream(url, topic)
                print("The broker closed the stream.")
            except urllib.error.HTTPError as e:
                # brokerul a refuzat abonarea (ex. topic invalid): n-are rost sa incercam iar
                print(f"{e.code} {e.reason}: {e.read().decode('utf-8')}")
                return 1
            except (urllib.error.URLError, OSError, json.JSONDecodeError) as e:
                print("Broker unreachable:", e)
            print("Trying again in 3 s...")
            time.sleep(3)
    except KeyboardInterrupt:
        return 0


def read_stream(url, topic):
    # Raspunsul nu se termina: il citim linie cu linie, pe masura ce vine (NDJSON).
    # urllib decodeaza singur chunked transfer encoding.
    with urllib.request.urlopen(f"{url}/topics/{topic}/stream") as response:
        print(f"Subscribed to '{topic}'. Waiting for messages (Ctrl+C to quit)...")
        for raw in response:   # cate o linie; asteapta pana vine urmatoarea
            line = raw.decode("utf-8").strip()
            if line == "":
                continue       # prima linie, goala: brokerul doar ne-a confirmat abonarea
            message = json.loads(line)
            print(to_text(message["topic"], message["sender"], message["body"]), flush=True)


if __name__ == "__main__":
    sys.exit(main())
