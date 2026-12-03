"""Batch 243, tag dg: 0x006862E8, the player entity constructor (vtable 0x00B39460).

Every callee is a logging stub (the base constructors, the member constructors, the array constructor, the setup steps and the 0x0078168C notification).
The stack holds the parent, the player index, the setup argument and the base data record; the table row the player index selects is read from 0x00AAAD00 + index * 68.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

OBJ = 0x40200000
BASE = 0x40300000
GLOBAL = 0x9CB9A8
TABLE = 0xAAAD00

TC = ("ecx",)
SPECS = [
    Stub(0x770748, regs=TC, args=1, pop=4),
    Stub(0x6A8CAC, regs=TC), Stub(0x6A6E50, regs=TC), Stub(0x6A3754, regs=TC), Stub(0x6ACC9C, regs=TC), Stub(0x6A7D34, regs=TC),
    Stub(0x858736, args=5, pop=0x14),
    Stub(0x6A7BBC, regs=TC), Stub(0x6989E0, regs=TC), Stub(0x6982EC, regs=TC), Stub(0x7C11C0, regs=TC), Stub(0x697F48, regs=TC),
    Stub(0x6A90E4, regs=TC), Stub(0x6989D0, regs=TC), Stub(0x6A2E30, regs=TC), Stub(0x6A2EBC, regs=TC), Stub(0x696454, regs=TC),
    Stub(0x686984, regs=TC, args=1, pop=4), Stub(0x696370, regs=TC, args=1, pop=4), Stub(0x6960E4, regs=TC, args=1, pop=4),
    Stub(0x695E00, regs=TC), Stub(0x695FFC, regs=TC), Stub(0x696334, regs=TC, args=1, pop=4), Stub(0x696060, regs=TC, args=1, pop=4),
    Stub(0x695DAC, regs=TC, args=1, pop=4), Stub(0x695C10, regs=TC, args=1, pop=4), Stub(0x695D8C, regs=TC), Stub(0x696038, regs=TC),
    Stub(0x695B48, regs=TC, args=1, pop=4), Stub(0x695AD4, regs=TC, args=1, pop=4), Stub(0x78168C, args=1),
]

BYTE_OFFSETS = (1, 2, 0xE7, 0x103, 0x11F, 0x13B, 0x157)


def base_record(cells=None, seed=0x5A):
    """The base data record (0x400 bytes); cells maps an offset to a byte."""
    data = bytearray(bytes([seed]) * 0x400)
    for offset, value in (cells or {}).items():
        data[offset] = value
    return (BASE, bytes(data))


def run(index, parent=0x40100008, setup=0x1234, record=None, seed=0xEE, entity_global=0xCAFE0001, rows=None):
    """One constructor call; rows maps a table row address to its dword."""
    regions = [(OBJ, bytes([seed]) * 0x1000), record or base_record(), (GLOBAL, dword(entity_global))]
    for address, value in (rows or {}).items():
        regions.append((address, dword(value)))
    return scenario(IMAGE["read"], 0x6862E8, 1692, regions, SPECS, ecx=OBJ, stack=[parent, index, setup, BASE])


IMAGE = {}


def generate(read):
    """Write the fixture."""
    IMAGE["read"] = read
    vectors = []
    row = lambda index: (TABLE + index * 68) & 0xFFFFFFFF
    for index in (0, 1, 2, 3):
        vectors.append(run(index, rows={row(index): 0x11110000 + index}))
    for seed in (0x00, 0xFF):
        vectors.append(run(2, seed=seed, rows={row(2): 0xA5A5A5A5}))
    for parent, setup in ((0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (0x40100008, 0x80000000)):
        vectors.append(run(1, parent=parent, setup=setup, rows={row(1): 0x2222}))
    for index in (0x10001, 0xFFFF, 0xFFFFFFFF, 0x80000000, 0x12340003):
        vectors.append(run(index, rows={row(index): 0x77665544}))
    for value in (0, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(1, entity_global=value, rows={row(1): value}))
    offsets = {offset: 0 for offset in BYTE_OFFSETS}
    vectors.append(run(0, record=base_record(offsets, 0), rows={row(0): 1}))
    vectors.append(run(0, record=base_record({offset: 0xFF for offset in BYTE_OFFSETS}, 0), rows={row(0): 1}))
    vectors.append(run(1, record=base_record({offset: 0x80 + k for k, offset in enumerate(BYTE_OFFSETS)}, 0x11), rows={row(1): 1}))
    write("006862E8_player_entity_constructor.json", vectors)
