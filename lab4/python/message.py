# La fel ca Message.ToString() din C#: cum afiseaza subscriberul un mesaj.
#   [grades] teacher: Lab 3 grades are online


def to_text(topic, sender, body):
    return f"[{topic}] {sender}: {body}"
