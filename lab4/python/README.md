# Lab 4 – Python clients

A publisher and a subscriber in Python, for both parts. They work with the C# brokers
(`Http/Broker` and `Grpc/Broker`) next to the C# clients. This shows that the HTTP API and
the gRPC contract do not depend on the language:

- **HTTP:** the Python programs speak the same REST API and JSON. They use only the
  standard library (`urllib`, `json`), with nothing to install.
- **gRPC:** the Python code is generated from the same `../Grpc/broker.proto` as the C# code,
  with `grpc_tools.protoc`.

## Install (once)

Python 3.10 or newer. Run from the `lab4/python` folder:

```
pip install -r requirements.txt
python -m grpc_tools.protoc -I ../Grpc --python_out=. --grpc_python_out=. ../Grpc/broker.proto
```

The second command generates `broker_pb2.py` (the messages) and `broker_pb2_grpc.py`
(`BrokerStub`, the client). They are not in Git: generate them again after every change to
`broker.proto`. The HTTP programs need neither step.

## Run

Start the broker as usual, from the `lab4` folder (`dotnet run --project Http/Broker -- 5000`
or `dotnet run --project Grpc/Broker -- 6000`). Then, from `lab4/python`:

```
python http_subscriber.py localhost:5000 grades
python http_publisher.py  localhost:5000 grades teacher t-teacher

python grpc_subscriber.py localhost:6000 grades
python grpc_publisher.py  localhost:6000 grades teacher t-teacher
```

The parameters, the `/topics` command and the output are the same as in the C# programs.
A Python publisher reaches the C# subscribers and a C# publisher reaches the Python subscribers.
The errors are the same too: `401` / `403` over HTTP, and `UNAUTHENTICATED` / `PERMISSION_DENIED`
over gRPC (Python writes the gRPC status codes in capitals).

## Files

| File | C# equivalent | What it does |
|---|---|---|
| `http_publisher.py` | `Http/Publisher` | `POST /topics/{topic}/messages` with `urllib`, token in `Authorization` |
| `http_subscriber.py` | `Http/Subscriber` | `GET /topics/{topic}/stream`, reads the NDJSON lines as they arrive |
| `grpc_publisher.py` | `Grpc/Publisher` | `Publish` / `ListTopics`, token in the metadata |
| `grpc_subscriber.py` | `Grpc/Subscriber` | `Subscribe`, reads the stream |
| `address.py` | `Common/Address.cs` | `localhost:5000` → `http://localhost:5000` (HTTP) or `localhost:5000` (gRPC) |
| `message.py` | `Message.ToString()` | `[grades] teacher: ...` |
