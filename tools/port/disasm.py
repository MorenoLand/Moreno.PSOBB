"""Disassemble original functions by hex address: disasm.py 6162a4 616a64 ..."""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "src2" / "oracle"))
from vectors import image_reader  # noqa: E402
from capstone import Cs, CS_ARCH_X86, CS_MODE_32  # noqa: E402

def functions():
    out = {}
    for line in (ROOT / "recomp/data/functions.tsv").read_text().splitlines()[1:]:
        p = line.split("\t")
        try:
            out[int(p[0], 16)] = (p[1], int(p[2]), p[5] if len(p) > 5 else "")
        except (ValueError, IndexError):
            pass
    return out

def main():
    read = image_reader()
    fns = functions()
    md = Cs(CS_ARCH_X86, CS_MODE_32)
    for arg in sys.argv[1:]:
        if "+" in arg:
            a, n = arg.split("+"); addr, size = int(a, 16), int(n, 0); name, callees = "range", ""
        else:
            addr = int(arg, 16)
            name, size, callees = fns.get(addr, ("?", 64, ""))
        print(f"; ==== 0x{addr:08X} {name} size {size} callees {callees}")
        code = read(addr, size)
        for ins in md.disasm(code, addr):
            print(f"  {ins.address:08x}: {ins.bytes.hex():<20} {ins.mnemonic} {ins.op_str}")
        print()

main()
