"""Batch 198, tag u: 0x006301E8..0x00630C44, the three mine (bm_o_mine.bml) field objects and their factories."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
ARCH = 0x40400000
PARENT = 0x40500000
ALLOC = 0x40600000

VTABLES = {0: 0xB2A820, 1: 0xB2AA20, 2: 0xB2AC20}
CONSTRUCTORS = {0: 0x00630338, 1: 0x006306A0, 2: 0x00630A08}
FACTORIES = {0: 0x006302BC, 1: 0x00630624, 2: 0x0063098C}
DESTRUCTORS = {0: 0x00630254, 1: 0x00630598, 2: 0x00630900}
DELETING = {0: 0x00630230, 1: 0x00630574, 2: 0x006308DC}
EFFECTS = {1: 0x00630600, 2: 0x00630968}
FLOAT_BLOCK = (0x932D08, 0x40)
TYPE_NAMES = (0x9C6098, 0x10)


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int) or ("f", float)."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def mine_object(kind, fields=()):
    """A mine object image: position, scale pair, flags and the three counts."""
    base = [(0x30, 0x00010002), (0x38, ("f", 1.5)), (0x3C, ("f", -2.5)), (0x40, ("f", 8.0)), (0x68, ("f", 2.0)), (0x6C, ("f", 3.0)),
            (0x84, 2), (0x88, 3), (0x8C, 4), (0x300, 0x11112222), (0x32E, ("h", 0x7777)), (0x364, ("h", 0x1234))]
    return OBJ, build(0x400, base + list(fields))


def regions(read, rank=0, archive=ARCH, parent=PARENT, floats=None):
    """The vtables, type names, float constants and globals every mine vector needs."""
    block = bytearray(read(*FLOAT_BLOCK))
    for offset, value in (floats or {}).items():
        struct.pack_into("<f", block, offset, value)
    return [
        (0xB2A820, bytes(read(0xB2A820, 0x20))), (0xB2AA20, bytes(read(0xB2AA20, 0x20))), (0xB2AC20, bytes(read(0xB2AC20, 0x20))),
        (TYPE_NAMES[0], bytes(read(*TYPE_NAMES))), (FLOAT_BLOCK[0], bytes(block)),
        (0xA8EF98, dword(archive)), (0xA9CD68, dword(rank)), (0xACA350, dword(parent)),
    ]


def stubs(models=(0xA1A10001, 0xA1A10002), textures=(0xB2B20001, 0xB2B20002), allocation=ALLOC):
    """Every callee of the mine functions."""
    return [
        Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1, ret=allocation), Stub(0x0050B510, args=2, deref=[(0, 12)]),
        Stub(0x0062ED74, regs=("ecx",), args=1, pop=4), Stub(0x0062EA3C, regs=("ecx",), args=1, pop=4),
        Stub(0x0077A1F4, regs=("ecx",)), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models)),
        Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=list(textures)), Stub(0x0062DF24, regs=("ecx",)),
        Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x0062EE7C, regs=("ecx",)),
        Stub(0x0062F050, regs=("ecx",)), Stub(0x0062F950, regs=("ecx",)),
    ]


def extra(models=(0xA1A10001, 0xA1A10002), textures=(0xB2B20001, 0xB2B20002), allocation=ALLOC):
    """The values the test host replays."""
    return {"models": list(models), "textures": list(textures), "allocation": allocation}


def vectors_for(read):
    """Every function of the three mines and the neighbouring deleting destructors."""
    vectors = []

    def run(entry, size, obj=None, ecx=OBJ, stack=(), regs=None, **kw):
        image = obj or mine_object(0)
        vectors.append(scenario(read, entry, size, [image] + (regs if regs is not None else regions(read)), stubs(**kw), ecx=ecx,
                                stack=stack, registers=dict(FPU), **extra(**kw)))

    # The deleting destructors, both neighbours included.
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        run(0x006301E8, 33, stack=[flags])
        run(0x0063020C, 33, stack=[flags])
        for kind in range(3):
            run(DELETING[kind], 33, stack=[flags])
    for kind in range(3):
        run(DESTRUCTORS[kind], 102)
    for kind in (1, 2):
        run(EFFECTS[kind], 36)

    # The factories.
    for kind in range(3):
        for allocation in (ALLOC, 0):
            for parent, argument in ((PARENT, 0x40800000), (0, 7), (0xFFFFFFFF, 0xFFFFFFFF)):
                run(FACTORIES[kind], 124, stack=[argument],
                    regs=regions(read, parent=parent) + [(ALLOC, build(0x400, [(0x38, ("f", 4.5)), (0x68, ("f", 1.5)), (0x84, 5), (0x88, 9)]))],
                    allocation=allocation)

    # The constructors: the count clamps (each guard both ways), the rank branch, the float derivation and the archive entries.
    counts = {0: (0x84, (0xFFFFFFFF, 0, 1, 7, 0x7FFFFFFF, 0x80000000)),
              1: (0x88, (0xFFFFFFFF, 0, 1, 4, 5, 6, 0xE, 0xF, 0x10, 0x11, 0x12, 0x13, 0x7FFFFFFF, 0x80000000)),
              2: (0x8C, (0xFFFFFFFF, 0, 1, 7, 0x7FFFFFFF, 0x80000000))}
    for kind in range(3):
        entry = CONSTRUCTORS[kind]
        for rank in (0, 3, 1, 0xFFFFFFFF):
            for second in (0, 3, 6, 100, 0xFFFFFFFB):
                for first, third in ((2, 4), (0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (9, 1)):
                    if rank not in (0, 3) and (second, first) not in ((3, 2), (100, 9)):
                        continue
                    obj = mine_object(kind, [(0x84, first), (0x88, second), (0x8C, third), (0x68, ("f", 2.5 * kind + 0.75)),
                                             (0x6C, ("f", -3.25))])
                    run(entry, 572, obj=obj, stack=[PARENT, 0x40800000], regs=regions(read, rank=rank))
        for offset, values in (counts[0], counts[1], counts[2]):
            for value in values:
                obj = mine_object(kind, [(offset, value)])
                run(entry, 572, obj=obj, stack=[0, 0xFFFFFFFF], regs=regions(read, rank=3, archive=0xA8000000 + kind))
        for floats in ({0x00: 1.0e9, 0x04: -0.5, 0x08: 7.25, 0x0C: 0.1, 0x10: 3.0, 0x14: 123.456, 0x18: 1.0e-9, 0x1C: 5.5, 0x20: 9.75,
                        0x24: 0.2, 0x28: -4.0, 0x2C: 6.5, 0x30: 1.25, 0x34: 2.75, 0x38: 8.5, 0x3C: -1.5},):
            for rank in (3, 5):
                obj = mine_object(kind, [(0x68, ("f", 1234.5)), (0x6C, ("f", -0.001)), (0x84, 3), (0x88, 7)])
                run(entry, 572, obj=obj, stack=[PARENT, 1], regs=regions(read, rank=rank, floats=floats))
        for models, textures in (((0, 0), (0, 0)), ((0xFFFFFFFF, 1), (2, 0xFFFFFFFF))):
            run(entry, 572, stack=[PARENT, 0], models=models, textures=textures)
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    vectors = vectors_for(read)
    groups = [
        ("006301E8_bm_mine_destroy.json", lambda e: e in (0x006301E8, 0x0063020C, *DELETING.values(), *DESTRUCTORS.values(), *EFFECTS.values())),
        ("006302BC_bm_mine_first_factory.json", lambda e: e == FACTORIES[0]),
        ("00630624_bm_mine_second_factory.json", lambda e: e == FACTORIES[1]),
        ("0063098C_bm_mine_third_factory.json", lambda e: e == FACTORIES[2]),
        ("00630338_bm_mine_first_construct.json", lambda e: e == CONSTRUCTORS[0]),
        ("006306A0_bm_mine_second_construct.json", lambda e: e == CONSTRUCTORS[1]),
        ("00630A08_bm_mine_third_construct.json", lambda e: e == CONSTRUCTORS[2]),
    ]
    for name, accept in groups:
        write(name, [v for v in vectors if accept(v["entry"])])
