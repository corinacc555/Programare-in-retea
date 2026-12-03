import sys
import time

import grpc

from address import to_target
from message import to_text

# broker_pb2 si broker_pb2_grpc sunt generate din ../Grpc/broker.proto (vezi README).
try:
    import broker_pb2
    import broker_pb2_grpc
except ImportError:
    print("Generate the gRPC code first (from the lab4/python folder):")
    print("  python -m grpc_tools.protoc -I ../Grpc --python_out=. --grpc_python_out=. ../Grpc/broker.proto")
    sys.exit(1)

# python grpc_subscriber.py <broker> <topic>
# La fel ca Grpc/Subscriber din C#: afiseaza fiecare mesaj nou al topicului, imediat ce vine.


def main():
    args = sys.argv[1:]
    if len(args) != 2:
        print("Usage: python grpc_subscriber.py <broker> <topic>")
        print("  example: python grpc_subscriber.py localhost:6000 grades")
        return 1
    topic = args[1]

    with grpc.insecure_channel(to_target(args[0])) as channel:
        broker = broker_pb2_grpc.BrokerStub(channel)
        # Daca brokerul cade sau e repornit (Task 2), ne abonam din nou peste 3 secunde.
        try:
            while True:
                try:
                    read_stream(broker, topic)
                    print("The broker closed the stream.")
                except grpc.RpcError as e:
                    if e.code() == grpc.StatusCode.INVALID_ARGUMENT:
                        print(f"{e.code().name}: {e.details()}")
                        return 1   # topic invalid: n-are rost sa incercam iar
                    print(f"Broker unreachable: {e.code().name} {e.details()}")
                print("Trying again in 3 s...")
                time.sleep(3)
        except KeyboardInterrupt:
            return 0


def read_stream(broker, topic):
    call = broker.Subscribe(broker_pb2.SubscribeRequest(topic=topic))
    # Brokerul C# trimite antetul "subscribed" imediat ce ne-a abonat.
    # Daca a refuzat, antetul lipseste si eroarea vine la citirea stream-ului.
    headers = dict(call.initial_metadata())
    if "subscribed" in headers:
        print(f"Subscribed to '{topic}'. Waiting for messages (Ctrl+C to quit)...")
    # fiecare mesaj din stream, pe masura ce vine; bucla se termina cand brokerul inchide stream-ul
    for message in call:
        print(to_text(message.topic, message.sender, message.body), flush=True)


if __name__ == "__main__":
    sys.exit(main())
