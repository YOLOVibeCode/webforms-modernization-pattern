from collections import Counter, defaultdict
import emu2
units = emu2.units
INFO = emu2.INFO
seq = {}
for line in open("nls/sequences.txt"):
    hs, hk = line.rstrip("\n").split("\t"); seq[hs] = bytes.fromhex(hk)

# Fixed diacritic of each repeat mark, from "a" + mark.
ctx = {}
for line in open("nls/context.txt"):
    u, ax, xa = line.rstrip("\n").split("\t"); ctx[int(u,16)] = bytes.fromhex(ax)
REPEAT_DW = {}
for u, i in INFO.items():
    if i[0] == "repeat":
        p, d, c, e, s = emu2.parse_tail(ctx[u])
        REPEAT_DW[u] = (list(d) + [2, 2])[1]
# The vowel the prolonged sound mark takes after each kana primary, from kana + U+30FC.
VOWEL = {}
for u, i in INFO.items():
    if i[0] == "kana":
        k = seq.get(f"{u:04X}30FC")
        if k:
            p = emu2.parse_tail(k)[0]
            VOWEL[bytes(i[1])] = p[len(i[1]):]
PROLONGED = {0x30FC, 0xFF70}

def strip(b, v):
    b = list(b)
    while b and b[-1] == v: b.pop()
    return bytes(b)

def add_dw(a, b):
    v = (a + b) & 0xFF
    return v if v >= 2 else 2

def key(s, hyp=frozenset()):
    P = bytearray(); D = []; S = bytearray()
    G0 = []; G1 = []; G2 = []; M1 = []
    kana_seen = False; flags = set()
    last = None          # (entry bytes, dw index or None, kana info or None)
    prev_kind = None
    for idx, ch in enumerate(s):
        info = INFO[ch]; kind = info[0]
        if kind == "skip": continue
        if kind == "punct":
            pos = len(P) // 2
            enc = (-pos - 1) & 0xFFFF
            S += bytes([enc >> 8, enc & 0xFF]) + info[1][2:]
            last = (bytes([0x06, info[1][2]]), None, None)
        elif kind == "mark":
            dw = info[1][0]
            if "mark_after_punct_ignored" in hyp and prev_kind == "punct":
                pass
            elif D: D[-1] = add_dw(D[-1], dw)
            else: D.append(dw)
        elif kind == "normal":
            p, d, slots = info[1], info[2], info[3]
            if len(p) == 8 and 0xc0 <= p[0] <= 0xef:
                # a final consonant joins the vowel before it
                if p[2:7] == b"\xff\xff\xff\x03\xff" and p[:2] == b"\xec\x97" and last and len(last[0]) == 8 and last[0][:5] == b"\xec\x97\xff\xff\xff" and last[0][7] == 2 and p[7] != 2:
                    merged = last[0][:7] + p[7:8]
                    P[-8:] = merged
                    last = (merged, last[1], None)
                    prev_kind = kind
                    continue
            P += p
            D += list(d) + [2] * max(0, slots - len(d))
            if len(p) == 2: last = (bytes(p), len(D) - 1, None)
            elif len(p) == 4 and p[0] == 0xfd: last = (bytes([0x05, p[2]]), len(D) - 1, None)
            elif len(p) == 3: last = (bytes(p[:2]), None, None)
            else: last = None
        elif kind == "kana":
            p, d, e = info[1], info[2], info[3]
            g = e.split(b"\xff")
            P += p; D += (list(d) or [2])
            k = (g[0][0] if g[0] else 0xc6, g[1][1:] if len(g[1]) > 1 else b"", g[2])
            G0.append(k[0]); G1.append(k[1]); G2.append(k[2])
            kana_seen = True
            last = (bytes(p), len(D) - 1, k)
        elif kind == "repeat":
            if last is None:
                P += b"\xff\xff"
            else:
                entry, di, kinfo = last
                if kinfo is not None and ch in PROLONGED:
                    entry = VOWEL.get(entry, entry)
                P += entry
                D.append(REPEAT_DW[ch])
                if kinfo is not None:
                    G0.append(kinfo[0]); G1.append(kinfo[1]); G2.append(kinfo[2])
                    M1.append(bytes([0x02 + len(G0) - 1, 0x05 if ch in PROLONGED else 0x04]))
                last = (entry, len(D) - 1, kinfo)
        prev_kind = kind
    E = b""
    if kana_seen:
        E = strip(bytes(G0), 0xc6) + b"\xff" + b"".join(M1) + b"\x02" + b"".join(G1) + b"\xff" + b"".join(G2) + b"\xff"
    return bytes(P) + b"\x01" + strip(bytes(D), 2) + b"\x01" + b"\x01" + E + b"\x01" + bytes(S) + b"\x00", flags

def run(path="nls/corpus.txt", show=3):
    total = ok = 0
    bad = Counter(); examples = defaultdict(list)
    for line in open(path):
        hs, hk = line.rstrip("\n").split("\t")
        s = [int(hs[i:i+4], 16) for i in range(0, len(hs), 4)]
        k = bytes.fromhex(hk)
        if not s: continue
        mine, flags = key(s)
        total += 1
        if mine == k: ok += 1
        else:
            kinds = sorted(set(INFO[c][0] for c in s))
            tag = ",".join(kinds)
            bad[tag] += 1
            if len(examples[tag]) < show: examples[tag].append((hs, k.hex(" "), mine.hex(" ")))
    print(f"{path}: {ok}/{total} match")
    for tag, n in bad.most_common(10):
        print(n, tag)
        for ex in examples[tag][:show]: print("   ", ex[0], "\n     want", ex[1], "\n     mine", ex[2])
if __name__ == "__main__":
    import sys
    run(*(sys.argv[1:2] or []))
