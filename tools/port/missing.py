"""List unported (not ported, not absorbed) functions in [LO, HI) with sizes and callees: missing.py 0xLO 0xHI"""
import re, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
ORIG = re.compile(r"Original\(0x([0-9A-Fa-f]+)")
ported = set()
for p in (ROOT / "src2/PsoBB").rglob("*.cs"):
    ported.update(int(m.group(1), 16) for m in ORIG.finditer(p.read_text(encoding="utf-8")))
absorbed = set()
ab = ROOT / "src2/absorbed.tsv"
if ab.exists():
    for line in ab.read_text().splitlines():
        if line.strip() and not line.startswith("#"):
            absorbed.add(int(line.split("\t")[0], 16))
lo, hi = int(sys.argv[1], 16), int(sys.argv[2], 16)
total = n = 0
for line in (ROOT / "recomp/data/functions.tsv").read_text().splitlines()[1:]:
    p = line.split("\t")
    a = int(p[0], 16)
    if lo <= a < hi and a not in ported and a not in absorbed:
        cal = [c for c in p[5].split(",") if c]
        tags = ",".join(c + ("*" if int(c, 16) in ported else "") for c in cal)
        print(f"0x{a:08X} {int(p[2]):6d} {p[3]:<6} callers={p[4]:<3} callees={tags}")
        total += int(p[2]); n += 1
print(f"# {n} functions, {total} bytes (callee* = already ported)")
