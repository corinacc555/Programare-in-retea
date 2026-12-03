# La fel ca Common/Address.cs: adresa brokerului se scrie "localhost:5000" sau "http://localhost:5000".


# pentru HTTP: "localhost:5000" -> "http://localhost:5000"
def to_url(address):
    return address if "://" in address else "http://" + address


# pentru gRPC: canalul vrea doar "host:port", fara http://
def to_target(address):
    return address.split("://", 1)[-1]
