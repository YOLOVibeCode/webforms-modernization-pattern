from collections import Counter, defaultdict
units = {}
for line in open("nls/units.txt"):
    u, dv, none = line.rstrip("\n").split("\t")
    units[int(u, 16)] = bytes.fromhex(dv)

def parse_tail(k):
    """P 01 D 01 C 01 E 01 S 00, where P may hold 00/01 bytes: read from the end."""
    body = k[:-1]
    # special: after the last 01
    i = body.rfind(b"\x01"); s = body[i+1:]; body = body[:i]
    # extra: E may contain ff and c4.. but no 01
    i = body.rfind(b"\x01"); e = body[i+1:]; body = body[:i]
    i = body.rfind(b"\x01"); c = body[i+1:]; body = body[:i]
    i = body.rfind(b"\x01"); d = body[i+1:]; p = body[:i]
    return p, d, c, e, s

INFO = {}
for u, k in units.items():
    p, d, c, e, s = parse_tail(k)
    if c: INFO[u] = ("other", k); continue
    if not p and not d and not e and not s: INFO[u] = ("skip",)
    elif not p and s and not d and not e: INFO[u] = ("punct", s)
    elif not p and d and not s and not e: INFO[u] = ("mark", d)
    elif p == b"\xff\xff" and not d and not e and not s: INFO[u] = ("repeat",)
    elif p and e and not s: INFO[u] = ("kana", p, d, e)
    elif p and not e and not s:
        if len(p) == 3 and 169 <= p[0] <= 175: slots = 0
        elif len(p) == 4 and p[0] == 0xfd: slots = 1
        elif len(p) == 8 and 0xc0 <= p[0] <= 0xef: slots = 1   # jamo: one weight with 6 extra bytes?
        else: slots = len(p) // 2
        INFO[u] = ("normal", p, d, slots)
    else: INFO[u] = ("other", k)

def strip(b, v):
    b = list(b)
    while b and b[-1] == v: b.pop()
    return bytes(b)

def key(s):
    P = bytearray(); D = []; S = bytearray()
    G0 = []; G1 = []; G2 = []; marks1 = []
    kana_seen = False
    flags = set()
    last_kana = None
    for ch in s:
        info = INFO[ch]
        kind = info[0]
        if kind == "skip": continue
        if kind == "punct":
            pos = len(P) // 2
            enc = (-pos - 1) & 0xFFFF
            S += bytes([enc >> 8, enc & 0xFF]) + info[1][2:]
        elif kind == "mark":
            dw = info[1][0]
            if D: D[-1] = (D[-1] + dw) & 0xFF
            else: D.append(dw)
        elif kind == "normal":
            p, d, slots = info[1], info[2], info[3]
            if len(p) == 8: flags.add("jamo")
            P += p
            D += list(d) + [2] * max(0, slots - len(d))
            last_kana = None
        elif kind == "kana":
            p, d, e = info[1], info[2], info[3]
            g = e.split(b"\xff")
            P += p; D += (list(d) or [2])
            G0.append(g[0][0] if g[0] else 0xc6)
            G1.append(g[1][1:] if len(g[1]) > 1 else b"")
            G2.append(g[2])
            kana_seen = True
            last_kana = ch
        elif kind == "repeat":
            flags.add("repeat:%04X" % ch)
            P += b"\xff\xff"
        else:
            flags.add(kind)
    E = b""
    if kana_seen:
        E = strip(bytes(G0), 0xc6) + b"\xff" + b"\x02" + b"".join(G1) + b"\xff" + b"".join(G2) + b"\xff"
    return bytes(P) + b"\x01" + strip(bytes(D), 2) + b"\x01" + b"\x01" + E + b"\x01" + bytes(S) + b"\x00", flags

def run(path="nls/corpus.txt", show=3):
    total = ok = 0
    bad = Counter(); examples = defaultdict(list)
    for line in open(path):
        hs, hk = line.rstrip("\n").split("\t")
        s = [int(hs[i:i+4], 16) for i in range(0, len(hs), 4)]
        k = bytes.fromhex(hk)
        mine, flags = key(s)
        total += 1
        if mine == k: ok += 1
        else:
            tag = ",".join(sorted(f.split(":")[0] for f in flags)) or "plain"
            bad[tag] += 1
            if len(examples[tag]) < show: examples[tag].append((hs, k.hex(" "), mine.hex(" ")))
    print(f"{path}: {ok}/{total} match")
    for tag, n in bad.most_common(12):
        print(n, tag)
        for ex in examples[tag][:show]: print("   ", ex[0], "\n     want", ex[1], "\n     mine", ex[2])
if __name__ == "__main__":
    import sys
    run(*(sys.argv[1:2] or []))
