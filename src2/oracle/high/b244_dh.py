"""Batch 244, tag dh: 0x00686AA0, the player character task constructor (vtable 0x00B39460).

Every callee is a logging stub: the task entity base constructor, the member sub-object initialisers, the element-array constructor 0x00858736
(five stack arguments, ret 0x14) and the record readers. The constructor has no branches, so the vectors vary the record, the globals and the
bytes the object held before.
"""

import random

from vectors import write
from vectors_low import Stub, dword, scenario

OBJ = 0x40200000
OBJ_SIZE = 0xEC0
REC = 0x40210000
REC_SIZE = 0x500
PARENT = 0x40220000
COUNTER = 0x009CB9A8
ENTRY = 0x00686AA0
SIZE = 1872

ECX_ONLY = (0x006A8CAC, 0x006A6E50, 0x006A3754, 0x006ACC9C, 0x006A7D34, 0x006A7BBC, 0x006989E0, 0x006982EC, 0x007C11C0, 0x00697F48,
            0x006A90E4, 0x006989D0, 0x006A2E30, 0x006A2EBC, 0x00695F28, 0x00685F9C)
ECX_ONE_ARG = (0x00770748, 0x006871F0, 0x00696370, 0x00687348, 0x00687520, 0x00687560, 0x006877C8, 0x006AD264, 0x006ACE3C, 0x006877D8,
               0x00687E54, 0x00687E80, 0x00687EB0)


def stubs():
    """Every callee of the constructor."""
    result = [Stub(a, regs=("ecx",)) for a in ECX_ONLY]
    result += [Stub(a, regs=("ecx",), args=1, pop=4) for a in ECX_ONE_ARG]
    result.append(Stub(0x00858736, args=5, pop=0x14))
    result.append(Stub(0x00699FD8, regs=("ecx",), args=2, pop=8))
    return result


def vector(read, seed, record_seed, counter, parent, tweaks=None):
    """One construction; the object starts as seed bytes, the record as random bytes (negative tweak keys address the record)."""
    generator = random.Random(record_seed)
    record = bytearray(generator.randrange(256) for _ in range(REC_SIZE))
    obj = bytearray([seed]) * OBJ_SIZE
    for offset, value in (tweaks or {}).items():
        if offset < 0:
            record[-offset] = value
        else:
            obj[offset] = value
    regions = [(OBJ, bytes(obj)), (REC, bytes(record)), (COUNTER, dword(counter))]
    return scenario(read, ENTRY, SIZE, regions, stubs(), ecx=OBJ, stack=[parent, REC])


def generate(read):
    """Write the constructor fixture."""
    vectors = [
        vector(read, 0xEE, 1, 0x12345678, PARENT),
        vector(read, 0x00, 2, 0, 0),
        vector(read, 0xFF, 3, 0xFFFFFFFF, 0xDEADBEEF),
        vector(read, 0x5A, 4, 0x00A8FFD0, PARENT, {0x30: 0x0F, 0x31: 0xF0, 0x32: 0xAA, 0x33: 0x0F, 0x961: 0x80}),
        vector(read, 0xEE, 5, 7, PARENT, {0x30: 0, 0x33: 0x00, 0x961: 0x7F, 0x1C: 0xFF, 0x1D: 0xFF}),
        vector(read, 0xA5, 6, 0x80000000, PARENT, {0x30: 0xFF, 0x31: 0xFF, 0x32: 0xFF, 0x33: 0xFF, 0x961: 0x01}),
        vector(read, 0x11, 7, 1, PARENT, {0x961: 0xFF, 0x1C: 0x34, 0x1D: 0x12}),
        vector(read, 0xCC, 8, 0x40000000, 0x40230000, {0x961: 0x00}),
    ]
    write("00686AA0_player_character_task_constructor.json", vectors)
