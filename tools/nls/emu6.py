"""Reference for the C# port: .NET Framework 4.8's en-US comparison of two strings under
IgnoreCase | IgnoreKanaType | IgnoreWidth, from the table in LegacyTextOrder.txt (or the file the
environment variable NLS_TABLE names). A string is a list of UTF-16 code units.
for_keys=True gives GetSortKey's answer instead of Compare's (used only to check the table)."""
import os, sys
IGNORE, MARK, PUNCT, REPEAT, KANA, LETTER = range(6)
DIGRAPHS = {0x309F: (0x3088, 0x308A), 0x30FF: (0x30B3, 0x30C8)}

def add254(p, n):
    b = list(p); i = len(b) - 1
    while n:
        v = (b[i] - 2) + n
        b[i] = 2 + v % 254; n = v // 254; i -= 1
    return bytes(b)

def slots_of(p):
    if len(p) == 3: return 0                       # private use: the weight has no diacritic slot
    if len(p) == 4 and p[0] == 0xFD: return 1      # ideographs: one character, four bytes
    if len(p) == 8: return 1                       # conjoining jamo
    return len(p) // 2

def load(path):
    t = [(IGNORE,)] * 65536
    for line in open(path):
        if not line.strip() or line.startswith("#"): continue
        f = line.split()
        a, _, b = f[0].partition("-"); first = int(a, 16); last = int(b or a, 16)
        kind = f[1]
        for i, u in enumerate(range(first, last + 1)):
            if kind == "L":
                tok = f[2]; step = 0
                if tok.endswith("+"): tok, step = tok[:-1], i
                elif tok.endswith("/"): tok, step = tok[:-1], i // 2
                p = add254(bytes.fromhex(tok), step)
                d = [int(x, 16) for x in f[3].split(".")] if len(f) > 3 else []
                s = slots_of(p)
                t[u] = (LETTER, p, d + [2] * (s - len(d)))
            elif kind == "X":
                n = u - 0xE000; k = n // 4
                t[u] = (LETTER, bytes([0xA9 + k // 254, 2 + k % 254, 2 + 0x41 * (n % 4)]), [])
            elif kind == "M": t[u] = (MARK, int(f[2], 16))
            elif kind == "P": t[u] = (PUNCT, bytes.fromhex(f[2]))
            elif kind == "R": t[u] = (REPEAT, int(f[2], 16), "V" in f[3:])
            elif kind == "K":
                p = bytes.fromhex(f[2]); d = [] if f[3] == "-" else [int(x, 16) for x in f[3].split(".")]
                rest = f[4:]; small = "S" in rest; vowel = [bytes.fromhex(x) for x in rest if x != "S"]
                t[u] = (KANA, p, d or [2], small, vowel[0] if vowel else p)
            else: raise ValueError(line)
    return t

HERE = os.path.dirname(os.path.abspath(__file__))
TABLE = load(os.environ.get("NLS_TABLE") or os.path.join(HERE, "..", "..", "src", "Acme.OrderDesk.Adapters", "Net10", "LegacyTextOrder.txt"))

def is_v(p): return len(p) == 8 and p[:5] == b"\xec\x97\xff\xff\xff" and p[7] == 2
def is_t(p): return len(p) == 8 and p[:5] == b"\xec\x97\xff\xff\xff" and p[5] == 3 and p[7] != 2

def key(s, for_keys=False):
    units = []
    i = 0
    while i < len(s):
        c = s[i]
        # variation selectors 17 to 256 (U+E0100 to U+E01EF) are not there to the comparison
        if c == 0xDB40 and i + 1 < len(s) and 0xDD00 <= s[i + 1] <= 0xDDEF: i += 2; continue
        units += DIGRAPHS.get(c, (c,)) if not for_keys else (c,)
        i += 1
    P = bytearray(); D = []; S = bytearray()
    small = []; marks1 = []; kana = 0
    last = None            # what a repeat mark repeats: (primary entry, from a kana?)
    attach = False         # a combining mark here adds to the diacritic before it
    pending = 0; loose = 0 # marks that follow no letter: their weight goes to the next letter
    prev = None            # the entry of the code unit just before, for jamo
    for ch in units:
        e = TABLE[ch]; k = e[0]
        if k == IGNORE: prev = None; continue
        if k == PUNCT:
            at = (-(len(P) // 2) - 1) & 0xFFFF
            S += bytes([at >> 8, at & 0xFF]) + e[1]
            last = (bytes([0x06, e[1][0]]), False); attach = False if not for_keys else attach
        elif k == MARK:
            if for_keys:
                if D: v = (D[-1] + e[1]) & 0xFF; D[-1] = v if v >= 2 else 2
                else: D.append(e[1])
            elif attach: D[-1] += e[1]
            else: pending += e[1]; loose += 1
        elif k == LETTER:
            p, d = e[1], e[2]
            if prev is not None and is_v(prev) and is_t(p):
                P[-1] = p[7]; prev = None; continue        # a final consonant joins the vowel before it
            P += p; n0 = len(D); D += d
            if pending and len(D) > n0: D[n0] += pending; pending = 0
            if not for_keys: attach = len(D) > n0          # private use has no slot: a mark after it follows no letter
            if len(p) == 2: last = (p, False)
            elif len(p) == 4 and p[0] == 0xFD: last = (bytes([0x05, p[2]]), False)
            elif len(p) == 3: last = (p[:2], False)
            else: last = None
        elif k == KANA:
            P += e[1]; D += e[2]
            if pending: D[-len(e[2])] += pending; pending = 0
            small.append(0xC4 if e[3] else 0xC6); kana += 1
            last = (e[1], e); attach = True
        elif k == REPEAT:
            if last is None:
                P += b"\xff\xff"
                if not for_keys: attach = False
            else:
                entry, from_kana = last
                if from_kana and e[2]: entry = from_kana[4]
                P += entry; D.append(e[1])
                if pending: D[-1] += pending; pending = 0
                if from_kana:
                    small.append(0xC4 if from_kana[3] else 0xC6); kana += 1
                    marks1.append(bytes([0x02 + kana - 1, 0x05 if e[2] else 0x04]))
                last = (entry, from_kana); attach = True
        prev = e[1] if k == LETTER else None
    if pending: D.append(pending)
    while D and D[-1] == 2: D.pop()
    E = b""
    if kana:
        g0 = bytes(small).rstrip(b"\xc6")
        E = g0 + b"\xff" + b"".join(marks1) + b"\x02" + b"\xc4" * kana + b"\xff" + b"\xc4" * kana + b"\xff"
    if for_keys:
        return bytes(P) + b"\x01" + bytes(D) + b"\x01\x01" + E + b"\x01" + bytes(S) + b"\x00"
    return (bytes(P), tuple(D), E, bytes(S), loose)

def compare(a, b):
    ka, kb = key(a), key(b)
    return (ka > kb) - (ka < kb)
