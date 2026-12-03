import sys

import grpc

from address import to_target

# broker_pb2 si broker_pb2_grpc sunt generate din ../Grpc/broker.proto (vezi README).
# Acelasi contract ca in C#: de aici se vede ca gRPC genereaza codul in orice limbaj.
try:
    import broker_pb2
    import broker_pb2_grpc
except ImportError:
    print("Generate the gRPC code first (from the lab4/python folder):")
    print("  python -m grpc_tools.protoc -I ../Grpc --python_out=. --grpc_python_out=. ../Grpc/broker.proto")
    sys.exit(1)

# python grpc_publisher.py <broker> <topic> <name> [token]
# La fel ca Grpc/Publisher din C#: publica fiecare linie scrisa; "/topics" arata topicurile.


def main():
    args = sys.argv[1:]
    if len(args) < 3 or len(args) > 4:
        print("Usage: python grpc_publisher.py <broker> <topic> <name> [token]")
        print("  example: python grpc_publisher.py localhost:6000 grades teacher t-teacher")
        return 1
    topic, name = args[1], args[2]

    # Task 3: tokenul merge in metadata fiecarui apel Publish
    metadata = [("authorization", "Bearer " + args[3])] if len(args) == 4 else []

    # canal fara TLS, ca http:// din C#
    with grpc.insecure_channel(to_target(args[0])) as channel:
        broker = broker_pb2_grpc.BrokerStub(channel)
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
                    reply = broker.ListTopics(broker_pb2.ListTopicsRequest())
                    print("  " + ", ".join(f"{t.topic}={t.size}" for t in reply.topics))
                else:
                    request = broker_pb2.PublishRequest(topic=topic, sender=name, body=line)
                    reply = broker.Publish(request, metadata=metadata)
                    print(f"  published #{reply.id}")
            except grpc.RpcError as e:
                # UNAUTHENTICATED, PERMISSION_DENIED, INVALID_ARGUMENT, UNAVAILABLE...
                print(f"  {e.code().name}: {e.details()}")


if __name__ == "__main__":
    sys.exit(main())
