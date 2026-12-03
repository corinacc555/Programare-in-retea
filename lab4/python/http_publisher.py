import json
import sys
import urllib.error
import urllib.request

from address import to_url

# python http_publisher.py <broker> <topic> <name> [token]
# La fel ca Http/Publisher din C#: publica fiecare linie scrisa; "/topics" arata topicurile.
# Doar biblioteca standard (urllib), fara pachete instalate.


def main():
    args = sys.argv[1:]
    if len(args) < 3 or len(args) > 4:
        print("Usage: python http_publisher.py <broker> <topic> <name> [token]")
        print("  example: python http_publisher.py localhost:5000 grades teacher t-teacher")
        return 1
    url = to_url(args[0])
    topic, name = args[1], args[2]
    token = args[3] if len(args) == 4 else None

    print(f"Publishing to '{topic}' as {name}. Type a message and press Enter (/topics, Ctrl+Z to quit).")
    while True:
        try:
            line = input()
        except (EOFError, KeyboardInterrupt):
            return 0
        if line.strip() == "":
            continue
        try:
            if line.strip() == "/topics":
                show_topics(url)
            else:
                publish(url, topic, name, token, line)
        except urllib.error.HTTPError as e:
            # 400, 401, 403...: brokerul trimite motivul in {"error": "..."}
            print(f"  {e.code} {e.reason}: {e.read().decode('utf-8')}")
        except urllib.error.URLError as e:
            print("Cannot reach the broker:", e.reason)


def publish(url, topic, name, token, text):
    body = json.dumps({"sender": name, "body": text}).encode("utf-8")
    request = urllib.request.Request(f"{url}/topics/{topic}/messages", data=body, method="POST")
    request.add_header("Content-Type", "application/json")
    if token is not None:
        # Task 3: tokenul merge in header-ul Authorization, ca in C#
        request.add_header("Authorization", "Bearer " + token)
    with urllib.request.urlopen(request) as response:   # arunca HTTPError daca nu e 2xx
        message = json.loads(response.read())
        print(f"  published #{message['id']}")


def show_topics(url):
    with urllib.request.urlopen(f"{url}/topics") as response:
        print("  " + response.read().decode("utf-8"))


if __name__ == "__main__":
    sys.exit(main())
