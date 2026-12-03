# Lab 4 – A Message Broker

A publish/subscribe message broker in C# (.NET 10), in two versions that share the same core:

- **Part 1 – HTTP:** REST API with JSON, built on `HttpListener` (no ASP.NET Core).
- **Part 2 – gRPC:** the same broker with a Protocol Buffers contract (`Grpc/broker.proto`),
  built on `Grpc.AspNetCore` and `Grpc.Net.Client`.

Each version has three console programs: the broker, a publisher and a subscriber.

## Build

From the `lab4` folder:

```
dotnet build lab4.slnx
```

## Run

Run every command from the `lab4` folder. The broker reads `tokens.txt` and writes `data/` and `broker.log` there.

### Part 1 – HTTP

```
dotnet run --project Http/Broker -- 5000
dotnet run --project Http/Subscriber -- localhost:5000 grades
dotnet run --project Http/Publisher -- localhost:5000 grades teacher t-teacher
```

### Part 2 – gRPC

```
dotnet run --project Grpc/Broker -- 6000
dotnet run --project Grpc/Subscriber -- localhost:6000 grades
dotnet run --project Grpc/Publisher -- localhost:6000 grades teacher t-teacher
```

The parameters are the same in both parts:

| Program | Parameters |
|---|---|
| broker | `<port>` |
| publisher | `<broker address> <topic> <name> [token]` |
| subscriber | `<broker address> <topic>` |

Both brokers use the same `data` folder, so the ids go on from one part to the other. Run only one
broker at a time from the same folder. Each broker also keeps the messages in memory, so two brokers
running together would hand out the same ids.

The publisher publishes every line that you type, and `/topics` lists the topics and their sizes.
The subscriber prints every new message of its topic, for example `[grades] teacher: Lab 3 grades are online`.
If the broker stops, the subscriber tries again every 3 s.

### On two computers

Use the IP of the broker computer instead of `localhost`, and allow the port in the firewall.
For Part 1, Windows lets `HttpListener` listen on all addresses only as administrator. Without
that, the broker listens on `localhost` only. To allow it, run this once in an administrator terminal:

```
netsh http add urlacl url=http://+:5000/ user=Everyone
```

## Part 1 – the HTTP API

| Request | What it does | Answer |
|---|---|---|
| `POST /topics/{topic}/messages` | queues a message, body `{"sender": "...", "body": "..."}` | `202 Accepted` + the message |
| `GET /topics/{topic}/stream` | new messages, as they arrive | `200 OK`, stays open |
| `GET /topics` | the topics, and their sizes | `200 OK`, `[{"topic":"grades","size":3}]` |

A message, as the broker returns it and as it forwards it:

```json
{"id":17,"topic":"grades","sender":"teacher","body":"Lab 3 grades are online","time":"2026-12-03T10:15:00+02:00"}
```

The stream is NDJSON: one message per line (chunked transfer encoding). The first line is empty.
It only makes `HttpListener` send the headers right away, so the subscriber knows that it is subscribed.

Errors are JSON `{"error": "..."}`:

| Status | When |
|---|---|
| `400 Bad Request` | invalid topic (only `a-z 0-9 _ -`, 1–30 characters), body that is not JSON, empty or too long `sender` / `body` |
| `401 Unauthorized` + `WWW-Authenticate: Bearer` | no token, or an unknown token |
| `403 Forbidden` | good token, but not for this topic |
| `404 Not Found` | any other path |
| `500 Internal Server Error` | unexpected error (logged, the broker keeps running) |

You can also test with curl:

```
curl -X POST -H "Authorization: Bearer t-teacher" -d "{\"sender\":\"teacher\",\"body\":\"hi\"}" localhost:5000/topics/grades/messages
curl localhost:5000/topics
curl -N localhost:5000/topics/grades/stream
```

## Part 2 – gRPC

The contract is `Grpc/broker.proto`. All three programs build their code from it with `Grpc.Tools`.

| Call | Kind | Answer |
|---|---|---|
| `Publish(PublishRequest)` | unary | `PublishReply { id, time }` |
| `Subscribe(SubscribeRequest)` | server streaming | a `Message` for every new message of the topic |
| `ListTopics(ListTopicsRequest)` | unary | `ListTopicsReply { topics: [{topic, size}] }` |

The token goes in the metadata `authorization: Bearer <token>`. Errors: `InvalidArgument`
(invalid topic or message), `Unauthenticated` (no token or an unknown one), `PermissionDenied`
(token not allowed for the topic).

## How it works

- **Publish:** a single lock covers giving the message its id, saving it and putting it in the queue.
  Two publishers never get the same id, and the queue order is the id order. The answer is sent right away.
- **Delivery (producer–consumer):** the requests are the producers and put messages into a
  `BlockingCollection`. A single background thread is the consumer: it takes them out in order and
  writes each one to every subscriber of its topic. If a write to a subscriber fails, the broker removes
  that subscriber and the others go on receiving. In gRPC, a subscriber is also removed when its call
  is canceled.
- **Task 2 – restarts:** each topic has the file `data/<topic>.json` with all its messages. Each save first writes
  `<topic>.json.tmp`, then moves it over the old file in one atomic step (`File.Move(..., overwrite: true)`).
  If the broker is killed during the write, only the `.tmp` file is broken. After a restart, the ids
  continue from the last one on disk.
- **Task 3 – strangers:** `tokens.txt`, one line per token: `<token> <publisher> <topic1,topic2>` (`*` = every topic).

| Token | Publisher | May publish to |
|---|---|---|
| `t-teacher` | teacher | grades, news |
| `t-ana` | Ana | news |
| `t-admin` | admin | every topic |

- **Log:** one line for every request and every delivery, on the screen and in `broker.log`:
  time, client, action, topic, message id, result.

```
11:44:31.212 [::1]:57895            publish    grades       #41    202 accepted, token of teacher
11:44:31.214 [::1]:57894            deliver    grades       #41    ok
11:44:31.311 [::1]:57896            publish    grades       -      401 missing or unknown token
```

## Files

| File | What it does |
|---|---|
| `Common/Broker.cs` | what the broker does, for both parts: publish, subscribe, topic sizes |
| `Common/MessageStore.cs` | the messages of every topic, their ids, saving them to disk |
| `Common/Delivery.cs` | the queue, the subscribers and the background delivery thread |
| `Common/Tokens.cs` | reads `tokens.txt` and checks a token for a topic |
| `Common/Rules.cs` | which topics and messages are valid |
| `Common/Message.cs` | the message, and the JSON settings |
| `Common/Log.cs` | the log lines |
| `Common/Address.cs` | `localhost:5000` → `http://localhost:5000` |
| `Http/Broker/HttpServer.cs` | `HttpListener`: accepts requests and handles each one on the thread pool |
| `Http/Broker/Api.cs` | the routes of the REST API and their answers |
| `Http/Broker/HttpSubscriber.cs` | an open HTTP answer that receives messages |
| `Http/Publisher`, `Http/Subscriber` | the HTTP clients (`HttpClient`) |
| `Grpc/broker.proto` | the gRPC contract |
| `Grpc/Broker/BrokerService.cs` | the three gRPC calls |
| `Grpc/Broker/GrpcSubscriber.cs` | an open gRPC stream that receives messages |
| `Grpc/Publisher`, `Grpc/Subscriber` | the gRPC clients |
| `python/` | the same publisher and subscriber in Python, for HTTP and gRPC (see `python/README.md`) |
