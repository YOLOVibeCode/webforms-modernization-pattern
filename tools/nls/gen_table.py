"""Writes the table of sort weights the .NET 10 build carries, from the units recorded on .NET Framework.
Run it in the folder that holds nls/ (units.txt, context.txt and sequences.txt, written by RecordNls.cs):
    python3 gen_table.py OUTPUT [HEADER]
HEADER is a file whose text goes first: the comment lines at the top of LegacyTextOrder.txt."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import emu2, emu3
INFO = emu2.INFO
def v254(p):
    if any(b < 2 for b in p): return None
    x = 0
    for b in p: x = x * 254 + (b - 2)
    return x
def pua(u):
    n = u - 0xE000; k = n // 4
    return bytes([0xA9 + k // 254, 2 + k % 254, 2 + 0x41 * (n % 4)])
def field(u):
    i = INFO[u]; k = i[0]
    if 0xE000 <= u <= 0xF8FF:
        assert k == "normal" and i[1] == pua(u) and not i[2]
        return ("X",)
    if k == "skip": return ("I",)
    if k == "mark": assert len(i[1]) == 1; return ("M", "%02x" % i[1][0])
    if k == "punct": assert i[1][:2] == b"\xff\xff"; return ("P", i[1][2:].hex())
    if k == "repeat":
        return ("R", "%02x" % emu3.REPEAT_DW[u]) + (("V",) if u in emu3.PROLONGED else ())
    if k == "kana":
        g = i[3].split(b"\xff")
        assert g[1] == b"\x02\xc4" and g[2] == b"\xc4" and g[3] == b"" and g[0] in (b"", b"\xc4")
        vowel = emu3.VOWEL.get(bytes(i[1]))
        return ("K", i[1].hex(), ".".join("%02x" % x for x in i[2]) or "-") + (("S",) if g[0] else ()) + ((vowel.hex(),) if vowel else ())
    if k == "normal":
        p, d, slots = i[1], i[2], i[3]
        assert slots >= len(d), hex(u)
        return ("L", p.hex()) + ((".".join("%02x" % x for x in d),) if d else ())
    raise ValueError(hex(u))
F = [field(u) for u in range(65536)]
def same_run(a, b, n, mode):
    if mode == "=": return F[a] == F[b]
    if F[a][0] != "L" or F[b][0] != "L" or F[a][2:] != F[b][2:]: return False
    pa, pb = bytes.fromhex(F[a][1]), bytes.fromhex(F[b][1])
    if len(pa) != len(pb): return False
    x, y = v254(pa), v254(pb)
    return x is not None and y is not None and y == x + (n if mode == "+" else n // 2)
out = []
u = 0
while u < 65536:
    best = (1, "=")
    for mode in ("=", "+", "+/2"):
        if mode != "=" and F[u][0] != "L": continue
        n = 1
        while u + n < 65536 and same_run(u, u + n, n, mode): n += 1
        if n > best[0]: best = (n, mode)
    n, mode = best
    rng = "%04X" % u if n == 1 else "%04X-%04X" % (u, u + n - 1)
    f = F[u]
    if f[0] != "I":
        if mode != "=": f = (f[0], f[1] + ("+" if mode == "+" else "/")) + f[2:]
        out.append(" ".join((rng,) + f))
    u += n
header = open(sys.argv[2]).read() if len(sys.argv) > 2 else ""
open(sys.argv[1], "w").write(header + "\n".join(out) + "\n")
print(len(out), "lines")
