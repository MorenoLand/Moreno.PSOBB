"""Unicorn golden vectors for the functions at 0x00600000 and up, from batch 193 on.

Each module in src2/oracle/high/ exports generate(read) and writes its own fixtures with the vectors_low harness
(Stub, scenario). Running this file regenerates every module, or only the modules named on the command line
(by file stem, e.g. `vectors_high.py b193_a b193_b`).
"""

import importlib
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "high"))

from vectors import image_reader  # noqa: E402


def modules(names=()):
    """Return the generator modules in name order (all of them when names is empty)."""
    stems = sorted(p.stem for p in (HERE / "high").glob("*.py") if not p.stem.startswith("_"))
    if names:
        missing = [n for n in names if n not in stems]
        if missing:
            raise SystemExit(f"no generator module {missing}")
        stems = [s for s in stems if s in names]
    return [importlib.import_module(stem) for stem in stems]


def main(read=None, names=()):
    """Write every high-range fixture (or only those of the named modules)."""
    read = read or image_reader()
    for module in modules(names):
        module.generate(read)


if __name__ == "__main__":
    main(names=tuple(sys.argv[1:]))
