"""Batch 241, tag dd: 0x00682D60..0x00684494, the photon blast twins shot (vtable 0xB38960), aura task (0xB38B10), Mylla blast (0xB38BD8) and Pilla blast (0xB38CF0) members.

Callees outside the range are logging stubs; the functions inside the range run for real (a deleting destructor runs its destructor).
The virtual call of the destructors goes through the real vtable of the image, so its target is stubbed at the address the vtable holds.
The x87 control word is the 53-bit one the original runs with. Every float vector stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NINF = 0xFF800000
OBJ = 0x40200000
RECORD = 0x40500000
PARENT = 0x40700000
ENTITY = 0x40800000
ENTITY_B = 0x40810000
ENTITY_C = 0x40820000
ASSETS = 0x40900000
ROOT = 0x40910000
TIMELINE = 0x40920000
COUNTER = 0x40930000
TABLE = 0x40A00000
SAVE = 0x40B00000

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def image_region(address, length):
    """A region holding the image bytes at their real address."""
    return (address, image(address, length))


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(struct.pack("<I", fb(v)) for v in values))


def constants(*groups):
    """The float constants a function reads: the groups name the image ranges (a, b, c, d)."""
    ranges = {"a": (0x93C2F4, 12), "b": (0x93C318, 8), "c": (0x93C32C, 0x18), "d": (0x93C37C, 4), "e": (0x93C388, 4), "f": (0x93C42C, 0x28)}
    return [image_region(*ranges[group]) for group in groups]


def stubs(rets=None):
    """Every callee outside the range; rets maps the ident to its return list."""
    rets = rets or {}

    def ret(ident):
        return rets.get(ident, [0])

    return [
        Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA1F0, regs=("ecx",)),
        Stub(0x007B4D18, args=1, ret=ret(0x007B4D18)), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x00771E14, regs=("ecx",), args=1, pop=4, deref=[(0, 12)], ret=ret(0x00771E14)),
        Stub(0x007B51C4), Stub(0x007B8980, regs=("ecx",)), Stub(0x0067D488, args=4), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x00814298, args=4),
        Stub(0x008144B0, args=5), Stub(0x00683398, regs=("ecx",), args=5, pop=0x14, deref=[(2, 12)]), Stub(0x005CABA4, args=1, ret=ret(0x005CABA4)),
        Stub(0x005C2F74, args=1), Stub(0x0067C75C, regs=("ecx",), args=1, pop=4), Stub(0x0067D660, regs=("ecx",), args=1, pop=4), Stub(0x0067C7D8, regs=("ecx",)),
        Stub(0x007AA094, regs=("ecx",)), Stub(0x0067CC34, regs=("ecx",)), Stub(0x0067CC20, regs=("ecx",)), Stub(0x0067C61C, regs=("ecx",)),
        Stub(0x0067CB70, regs=("ecx",)), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x0044BBAC, regs=("ecx",), args=1, pop=4),
        Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082FA9C), Stub(0x0082FAAC), Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x0083046C, args=3),
        Stub(0x00830B08, args=1), Stub(0x0082D6FC, args=2), Stub(0x0067D5E0, regs=("ecx",)), Stub(0x007AA668, regs=("ecx",)), Stub(0x0067CCC8, regs=("ecx",)),
    ]


def run(entry, size, regions, rets=None, ecx=OBJ, stack=()):
    """One scenario; every stub's return list is kept for the replay."""
    stub_list = [stub for stub in stubs(rets) if stub.ident != entry]
    extra = {}
    for stub in stub_list:
        if stub.ident in (rets or {}):
            extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, stub_list, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00682D60_photon_blast_twins_shot.json", twins_vectors())
    write("0068306C_photon_blast_aura_task.json", aura_vectors())
    write("006837C0_photon_blast_mylla_object.json", mylla_vectors())
    write("00684090_photon_blast_pilla_object.json", pilla_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The twins shot.

def shot_cells(count=0, flags_record=RECORD + 0x100, vx=0.5, vy=0.25, vz=-1.5, pos=(1.5, -2.0, 3.25), status=0x0000):
    """The shot object's cells."""
    cells = {0x08: ("h", status), 0x38: pos[0], 0x3C: pos[1], 0x40: pos[2], 0x33C: vx, 0x340: vy, 0x344: vz, 0x34C: 0x5566, 0xA4: flags_record,
             0x370: ("h", count)}
    for k in range(min(count + 3, 9)):
        cells[0x35C + 2 * k] = ("h", 0x0100 + k)
    return cells


def shot_regions(cells=None, flags=0x100000, entities=(), ids=(), size=0x380):
    """The object, the flags record, the entity table, the entities and the constants."""
    table = [0] * 16
    regions = []
    for index, (address, entity_id, pos) in enumerate(entities):
        table[index] = address
        regions.append((address, blob(0x50, {0x1C: ("h", entity_id), 0x38: pos[0], 0x3C: pos[1], 0x40: pos[2]})))
    return [(OBJ, blob(size, cells if cells is not None else shot_cells())), (RECORD + 0x100, blob(0x40, {0x18: flags})), words(0xAAD6E0, *table)] + constants("a") + regions


def construct_regions(record_cells=None, size=0x380):
    """The object, the spawn record and the descriptor global."""
    cells = {0: 1.5, 4: -2.0, 8: 3.25, 0xC: 0.5, 0x10: 0.25, 0x14: -1.5, 0x18: 2.0, 0x1C: 0x7788}
    cells.update(record_cells or {})
    return [(OBJ, blob(size)), (RECORD, blob(0x20, cells)), words(0x9CB7D8, 0x2C05A900)]


def twins_vectors():
    """0x00682D60..0x00683068: the constructor and the update."""
    vectors = []
    for owner in (ENTITY, 0):
        for entity_id in (0x0007, 0xABCD0007 & 0xFFFFFFFF, 0xFFFF):
            vectors.append(run(0x00682D60, 351, construct_regions(), {0x007B4D18: [owner]}, stack=[RECORD, PARENT, entity_id]))
    for scale in (0.0, 1.0, -3.0, NAN, INF, 0x80000000, 1e30):
        for velocity in ((0.5, 0.25, -1.5), (NAN, 2.0, 1e30), (INF, -0.0, 0x00000001)):
            cells = {0x18: scale, 0xC: velocity[0], 0x10: velocity[1], 0x14: velocity[2]}
            vectors.append(run(0x00682D60, 351, construct_regions(cells), {0x007B4D18: [ENTITY]}, stack=[RECORD, PARENT, 3]))
    vectors.append(run(0x00682D60, 351, construct_regions({0: NAN, 4: INF, 8: 0x80000000}), {0x007B4D18: [ENTITY]}, stack=[RECORD, PARENT, 9]))

    # The update: a hit ends it, otherwise collisions run and the entity table is walked when the flag bit is set.
    entity_a = (ENTITY, 0x0100, (10.0, 11.0, 12.0))
    entity_b = (ENTITY_B, 0x0200, (20.0, 21.0, 22.0))
    entity_c = (ENTITY_C, 0x0300, (30.0, 31.0, 32.0))
    for hit in (1, 0, 2, 0xFFFFFFFF):
        for status in (0x0000, 0xFFFE, 0x0001):
            vectors.append(run(0x00682EC0, 396, shot_regions(shot_cells(status=status), entities=[entity_a]), {0x00771E14: [hit]}))
    for flags in (0x100000, 0, 0xFFEFFFFF, 0xFFFFFFFF, 0x00100001):
        vectors.append(run(0x00682EC0, 396, shot_regions(shot_cells(), flags=flags, entities=[entity_a, entity_b]), {0x00771E14: [0]}))
    # The table: empty, one new entity, a listed entity, a mix, entities after a null.
    for count in (0, 1, 2, 5):
        for entities in ((), (entity_a,), (entity_a, entity_b, entity_c)):
            cells = shot_cells(count=count)
            if count and entities:
                cells[0x35C] = ("h", 0x0200)
                cells[0x35E] = ("h", 0x0300) if count > 1 else ("h", 0x0200)
            vectors.append(run(0x00682EC0, 396, shot_regions(cells, entities=entities), {0x00771E14: [0]}))
    vectors.append(run(0x00682EC0, 396, shot_regions(shot_cells(), entities=[entity_a, (0, 0, (0.0, 0.0, 0.0)), entity_b]), {0x00771E14: [0]}))
    # The ninth id ends the walk; counts past it keep reading the table.
    for count in (7, 8, 9, 10, 12):
        vectors.append(run(0x00682EC0, 396, shot_regions(shot_cells(count=count), entities=[entity_a, entity_b, entity_c]), {0x00771E14: [0]}))
    cells = shot_cells(count=8)
    cells[0x35C + 2 * 3] = ("h", 0x0200)
    vectors.append(run(0x00682EC0, 396, shot_regions(cells, entities=[entity_a, entity_b, entity_c]), {0x00771E14: [0]}))
    # A full table of sixteen entities.
    many = [(0x40C00000 + 0x1000 * k, 0x0400 + k, (float(k), float(k) + 0.5, float(k) - 0.5)) for k in range(16)]
    vectors.append(run(0x00682EC0, 396, shot_regions(shot_cells(), entities=many), {0x00771E14: [0]}))
    vectors.append(run(0x00682EC0, 396, shot_regions(shot_cells(count=3), entities=many[:3] + many[8:]), {0x00771E14: [0]}))
    # Float edges of the position, the velocity and the lift.
    for pos, velocity in (((NAN, 1.0, 2.0), (0.5, 0.5, 0.5)), ((1.0, NAN, 2.0), (0.5, 0.5, 0.5)), ((1.0, 2.0, NAN), (0.5, 0.5, 0.5)), ((INF, 1.0, NINF), (0.5, 0.5, 0.5)),
                          ((1.0, 2.0, 3.0), (NAN, 0.5, NAN)), ((1e30, 1e30, 1e30), (1e30, 1e30, 1e30)), ((0x00000001, 0x80000000, 0x007FFFFF), (0x00000001, 0.0, 0x80000001))):
        cells = shot_cells(pos=pos, vx=velocity[0], vy=velocity[1], vz=velocity[2])
        vectors.append(run(0x00682EC0, 396, shot_regions(cells, entities=[entity_a]), {0x00771E14: [0]}))
        vectors.append(run(0x00682EC0, 396, shot_regions(cells, entities=[entity_a]), {0x00771E14: [1]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The aura task.

def aura_cells(frame=3, duration=0x37, phase=0, alpha=0.2, scale=(0.3, 0.4), step=0.1, blend=0.5, limit=2.0, inc=0.2, period=2, color=(0.25, 0.75, 0.125), flags=0x0000,
               angle=0x4000, vtable=0x00B38B10):
    """The aura task's cells."""
    return {0x00: vtable, 0x08: ("h", flags), 0x24: 0x2468, 0x34: 0x1357, 0x60: angle, 0x68: scale[0], 0x6C: 1.0, 0x70: scale[1], 0x90: 0x4444, 0x94: limit, 0x98: inc,
            0x9C: blend, 0xA0: alpha, 0xA4: color[0], 0xA8: color[1], 0xAC: color[2], 0xB0: frame, 0xB4: phase, 0xB8: 1.0, 0xBC: -2.0, 0xC0: 4.0, 0xC4: duration,
            0xC8: step, 0xCC: period}


def aura_regions(cells=None, flag_words=(0x00200820, 0x5A5A5A5A)):
    """The object, the render flag globals and the constants."""
    return [(OBJ, blob(0xD8, cells if cells is not None else aura_cells())), words(0xAF034C, flag_words[0]), words(0xAAB518, flag_words[1]), image_region(0x9FF9B0, 16)] + constants("a", "c")


def asset_regions(count=5, kind=0):
    """The blast assets, the node global and the colour table the constructor reads."""
    return [(OBJ, blob(0xD8)), words(0xA9049C, ASSETS), (ASSETS, blob(0x440, {0x42C: ROOT, 0x430: TIMELINE})), (ROOT, blob(0x40, {0x28: 0x1111, 0x2C: 0x2222})),
            (TIMELINE, blob(0x20, {0x14: COUNTER})), (COUNTER, blob(0x10, {4: count})), words(0x9CB880, 0xA9053C), image_region(0x9CB820, 0x60)] + constants("b", "d", "e")


def aura_vectors():
    """0x0068306C..0x0068377F: the destructors, the constructor, the update and the draw."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x0068306C, 33, aura_regions(), stack=[flags]))
    vectors.append(run(0x00683090, 77, aura_regions()))
    # The constructor: the kind, the count (signed fix), the entity lookup and the id word.
    for kind in (0, 1, 2, 5):
        for owner in (ENTITY, 0):
            vectors.append(run(0x006830E0, 411, asset_regions() + [(ENTITY, blob(0x50, {0x38: 7.5, 0x3C: -1.25, 0x40: 9.0}))], {0x007B4D18: [owner]},
                               stack=[PARENT, kind, 0x0042]))
    for count in (0, 1, 100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFF0000):
        vectors.append(run(0x006830E0, 411, asset_regions(count) + [(ENTITY, blob(0x50, {0x38: 7.5, 0x3C: -1.25, 0x40: 9.0}))], {0x007B4D18: [ENTITY]},
                           stack=[PARENT, 3, 0xABCD1234]))
    vectors.append(run(0x006830E0, 411, asset_regions() + [(ENTITY, blob(0x50, {0x38: NAN, 0x3C: INF, 0x40: 0x80000000}))], {0x007B4D18: [ENTITY]}, stack=[PARENT, 1, 5]))
    vectors.append(run(0x006830E0, 411, asset_regions() + [(ENTITY, blob(0x50, {0x38: 1.0, 0x3C: NAN, 0x40: 2.0}))], {0x007B4D18: [ENTITY]}, stack=[PARENT, 1, 5]))
    # The update: the phase switch on the frame, the three phases and their float guards.
    for frame, duration, phase in ((3, 0x37, 0), (0x37, 0x37, 0), (0x38, 0x37, 0), (0x38, 0x37, 1), (3, 0x37, 1), (3, 0x37, 2), (3, 0x37, 0xFFFFFFFF), (0, 0, 0), (0xFFFFFFFF, 5, 0),
                                   (0xFFFFFFFF, 0xFFFFFFFF, 1), (0x80000000, 0x7FFFFFFF, 1), (0x7FFFFFFF, 0x80000000, 0), (5, 0xFFFFFFFE, 1)):
        vectors.append(run(0x006834B4, 389, aura_regions(aura_cells(frame=frame, duration=duration, phase=phase))))
    for alpha, scale in ((0.2, (0.3, 0.4)), (1.0, (1.0, 0.4)), (1.5, (2.0, 0.4)), (0.99, (0.99, 0.5)), (NAN, (NAN, 0.5)), (0.0, (0x80000000, 0.0)), (-0.5, (-1.0, -2.0)),
                         (INF, (INF, INF)), (NINF, (NINF, NINF)), (0x00000001, (0x00000001, 0x00000001))):
        for step in (0.1, 0.5, 0.0, NAN, 0x80000000, INF):
            if step in (0.5, 0.0, NAN, 0x80000000, INF) and alpha not in (0.2, 1.0, NAN, 0.0):
                continue
            vectors.append(run(0x006834B4, 389, aura_regions(aura_cells(alpha=alpha, scale=scale, step=step, phase=0))))
            vectors.append(run(0x006834B4, 389, aura_regions(aura_cells(alpha=alpha, scale=scale, step=step, phase=1))))
    # The fade-out end: frames around duration + 1 / step.
    for step, duration in ((0.1, 0x37), (0.5, 0x37), (0.25, 10), (0.3, 0)):
        for delta in range(-2, 4):
            for base in (int(1.0 / step) + duration,):
                vectors.append(run(0x006834B4, 389, aura_regions(aura_cells(frame=(base + delta) & 0xFFFFFFFF, duration=duration, phase=1, step=step, alpha=0.5, scale=(0.5, 0.5)))))
    # The blend time: below, at and above the limit.
    for blend, limit, inc in ((0.5, 2.0, 0.2), (2.0, 2.0, 0.2), (3.0, 2.0, 0.2), (NAN, 2.0, 0.2), (0.5, NAN, 0.2), (0.5, 2.0, NAN), (0.0, 0.0, 0.2), (0x80000000, 0.0, 0.2)):
        vectors.append(run(0x006834B4, 389, aura_regions(aura_cells(blend=blend, limit=limit, inc=inc))))
    # The draw: the scale skips, the period and the alpha cap.
    for scale in ((0.3, 0.4), (0.0, 0.4), (0x80000000, 0.4), (0.3, 0.0), (0.3, 0x80000000), (NAN, 0.4), (0.3, NAN), (0.0, 0.0), (INF, -2.0)):
        vectors.append(run(0x0068363C, 324, aura_regions(aura_cells(scale=scale))))
    for frame, period in ((0, 2), (1, 2), (2, 2), (3, 3), (4, 4), (5, 1), (0xFFFFFFFF, 2), (7, 0xFFFFFFFF), (0x80000000, 3)):
        vectors.append(run(0x0068363C, 324, aura_regions(aura_cells(frame=frame, period=period))))
    for alpha in (0.2, 0.99, 1.0, 1.0000001, 1.5, NAN, 0x80000000, -2.0, INF, NINF, 0x00000001):
        vectors.append(run(0x0068363C, 324, aura_regions(aura_cells(alpha=alpha, frame=1))))
        vectors.append(run(0x0068363C, 324, aura_regions(aura_cells(alpha=alpha, frame=2))))
    for flag_words in ((0, 0), (0xFFFFFFFF, 0), (0x10, 0x20), (0x80000010, 0x7FFFFFFF)):
        vectors.append(run(0x0068363C, 324, aura_regions(aura_cells(frame=1), flag_words=flag_words)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The Mylla blast.

def mylla_cells(counter=10, started=1, state=0, owner_id=0x0044, fade=-0.5, step_word=0x00F5, power=0x1234, angle=0x4000):
    """The Mylla blast object's cells."""
    return {0x00: 0x00B38BD8, 0x24: 0x2468, 0x34: 0x1357, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: angle, 0xB8: ("h", state), 0x14C: ("h", step_word), 0x150: power,
            0x17C: ("h", owner_id), 0x184: fade, 0x194: ("h", 0x7777), 0x1A0: started, 0x1A4: counter}


def mylla_regions(cells=None, lights=(1, 2, 3, 4, 5, 6), flags=0x00000400):
    """The object, the vtable, the render and lighting globals, the saved copies and the constants."""
    block = blob(0x40, {0x0C: flags, 0x20: lights[0], 0x24: lights[1], 0x28: lights[2], 0x2C: lights[3], 0x30: lights[4], 0x34: lights[5]}, seed=0x5A)
    return [(OBJ, blob(0x1B0, cells if cells is not None else mylla_cells())), image_region(0xB38BD8, 0x40), (0xAF0340, block), (0xAAB500, blob(0x20, seed=0xCC))] + constants("f")


def mylla_rets(owner=ENTITY, alloc=0x40D00000):
    """The returns of the lookups and the allocation."""
    return {0x007B4D18: [owner], 0x005CABA4: [alloc]}


def owner_region(address=ENTITY, pos=(7.5, -1.25, 9.0), owner_id=0x0033):
    """The owner entity."""
    return (address, blob(0x50, {0x1C: ("h", owner_id), 0x38: pos[0], 0x3C: pos[1], 0x40: pos[2]}))


def mylla_vectors():
    """0x006837C0..0x00683F8E: the destructors, the update and the draw."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x006837C0, 33, mylla_regions(), stack=[flags]))
    vectors.append(run(0x006837E4, 101, mylla_regions()))
    # The update: each counter value that matters, with and without the owner and the started word.
    counters = (0, 1, 49, 50, 51, 98, 99, 100, 101, 115, 116, 117, 118, 119, 120, 121, 122, 123, 200, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFF9B)
    for counter in counters:
        for owner in (ENTITY, 0):
            for started in (1, 0):
                if (owner == 0 or started == 0) and counter not in (50, 99, 100, 116, 117, 119, 121, 0xFFFFFFFF):
                    continue
                vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=counter, started=started)) + [owner_region()], mylla_rets(owner)))
    # The state reset at the cue frame.
    for state in (0, 1, 2, 0xFFFF, 0x8001, 0xFFFFFFFF):
        for counter in (99, 100, 50):
            vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=counter, state=state)) + [owner_region()], mylla_rets()))
    # The aura allocation and the owner effects.
    for alloc in (0x40D00000, 0):
        vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=50, started=0)) + [owner_region()], mylla_rets(ENTITY, alloc)))
    for fade in (-0.5, -1.0, -1.0000001, -0.99, 0.0, 2.0, NAN, INF, NINF, 0x80000000, 0x00000001):
        for counter in (116, 117, 200):
            if counter == 116 and fade != -0.5:
                continue
            vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=counter, fade=fade)) + [owner_region()], mylla_rets()))
    for step_word in (0x0000, 0x00F0, 0x00F1, 0x00FF, 0x0100, 0xFFFF, 0x1234):
        vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=30, step_word=step_word)) + [owner_region()], mylla_rets()))
    for owner_id in (0x0033, 0, 0xFFFF):
        vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=121, owner_id=owner_id)) + [owner_region(owner_id=owner_id)], mylla_rets()))
    for pos in ((NAN, NAN, NAN), (INF, INF, INF), (0x80000000, NINF, 0x00000001), (1e30, 1e30, 1e30), (-60.0, -45.0, 0.0), (1.0, -45.0, 3.0)):
        for counter in (50, 117, 119, 121):
            vectors.append(run(0x00683BFC, 858, mylla_regions(mylla_cells(counter=counter, started=0 if counter == 50 else 1)) + [owner_region(pos=pos)], mylla_rets()))
    # The draw: unstarted ends at once; started runs the render passes and restores the globals.
    vectors.append(run(0x00683F58, 311, mylla_regions(mylla_cells(started=0))))
    for started in (1, 2, 0xFFFFFFFF):
        for flags in (0x00000000, 0x00000400, 0xFFFFFFFF, 0x00200820):
            vectors.append(run(0x00683F58, 311, mylla_regions(mylla_cells(started=started), flags=flags)))
    for lights in ((1, 2, 3, 4, 5, 6), (0, 0, 0, 0, 0, 0), (0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0x12345678, 0x9ABCDEF0, 0x0F0F0F0F)):
        vectors.append(run(0x00683F58, 311, mylla_regions(mylla_cells(), lights=lights)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The Pilla blast.

def pilla_regions(asset=0x40E00000):
    """The object, the vtable and the asset global."""
    return [(OBJ, blob(0x1B0, {0: 0x00B38CF0})), image_region(0xB38CF0, 0x40), words(0xA9056C, asset), words(0xA9054C, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE)]


def pilla_vectors():
    """0x00684090..0x0068416B: the tuning, the destructors and the asset release."""
    vectors = [run(0x00684090, 31, [words(0xA9054C, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE)])]
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x006840B0, 33, pilla_regions(), stack=[flags]))
    vectors.append(run(0x006840D4, 118, pilla_regions()))
    for asset in (0x40E00000, 0, 0xFFFFFFFF):
        vectors.append(run(0x0068414C, 30, pilla_regions(asset)))
    return vectors
