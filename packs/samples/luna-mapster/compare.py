"""Compares the HTTP exchanges recorded against the API with the pack and the one without it.

Usage: python3 -I compare.py <with-pack.jsonl> <stock.jsonl>

Each line is one exchange: {"step", "status", "location", "contentType", "body"} with the body as the raw
text the API sent. Only what has to differ between two runs is replaced before comparing, in the raw
text (so number formats, property order and spacing still count): each id by its order of first
appearance, Problem Details' traceId, and the discontinuedAt time the handler stamps. Lists come
back ordered by id, and ids are random, so the items of a list ("items": [...]) are compared as a set
of byte strings: each item must be identical, in any order. Exit code 1 on any difference, with the
step, the field and both values.
"""
import json
import re
import sys

GUID = re.compile(r"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}")
VARYING = [
    (re.compile(r'"traceId":"[^"]*"'), '"traceId":"<trace>"'),
    (re.compile(r'"discontinuedAt":"[^"]*"'), '"discontinuedAt":"<now>"'),
]


def load(path):
    ids = {}

    def stable(text):
        text = GUID.sub(lambda m: ids.setdefault(m.group(0), f"<id{len(ids) + 1}>"), text or "")
        for pattern, replacement in VARYING:
            text = pattern.sub(replacement, text)
        return text

    rows = []
    with open(path, encoding="utf-8") as file:
        for line in file:
            row = json.loads(line)
            rows.append({key: stable(value) if isinstance(value, str) and key != "step" else value
                         for key, value in row.items()})
    return rows


def split_items(text):
    """Cuts a body into (before the items, the raw text of each item sorted, after the items)."""
    key = '"items":['
    start = text.find(key)
    if start < 0:
        return text, [], ""
    decoder, position, items = json.JSONDecoder(), start + len(key), []
    while text[position] != "]":
        _, end = decoder.raw_decode(text, position)
        items.append(text[position:end])
        position = end + (1 if text[end] == "," else 0)
    return text[:start + len(key)], sorted(items), text[position:]


def main(pack_path, stock_path):
    pack, stock = load(pack_path), load(stock_path)
    if len(pack) != len(stock):
        print(f"FAIL: {len(pack)} exchanges with the pack, {len(stock)} without")
        return 1

    differences = 0
    for mine, theirs in zip(pack, stock):
        for key in ("step", "status", "location", "contentType", "body"):
            same = mine.get(key) == theirs.get(key) or (
                key == "body" and split_items(mine[key]) == split_items(theirs[key]))
            if not same:
                differences += 1
                print(f"FAIL {mine['step']}: {key} differs\n  with pack: {mine.get(key)}\n  stock:     {theirs.get(key)}")

    total_bytes = sum(len(row["body"]) for row in pack)
    if differences:
        return 1
    print(f"  identical: {len(pack)} exchanges, {total_bytes} bytes of JSON, same status, Location and Content-Type")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1], sys.argv[2]))
