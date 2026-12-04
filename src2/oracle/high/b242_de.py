"""Batch 242, tag de: 0x00684494..0x00685514, the Pilla blast task (vtable 0xB38CF0), the blast ring task (0xB38D50), the Youlla companion task (0xB38DD0), the composite blast task (0xB39460) and the entity thunks.

Callees outside the range are logging stubs; the functions inside the range run for real (the composite destructor runs the five small release functions, the Pilla update runs the shockwave spawn).
The object cells are sparse regions, so the port may only touch the cells the original touches. The x87 control word is the 53-bit one the original runs with. Every float vector stays on quiet NaNs.
The two deleting destructors at 0x0068539C and 0x00685438 are not in the function table (the gaps between 0x00685394 and 0x006853B8, and 0x0068541C and 0x00685454).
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
ENTITY = 0x40300000
OWNERS = 0x40310000
TARGET_RECORD = 0x40320000
BLOCK = 0x40400000
PART = 0x40500000
PART_VTABLE = 0x40510000
HELD_A = 0x40520000
HELD_B = 0x40530000
FOLLOWED = 0x40540000
ASSETS = 0x40600000
ASSET_ROOT = 0x40610000
ASSET_ENTRY = 0x40620000
ASSET_HANDLE_RECORD = 0x40630000
VIRTUAL_VTABLE = 0x40700000

FN_PART_DELETE = 0x00619000
FN_FORWARD = 0x0061A000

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


def cells(base, mapping):
    """Sparse regions at base + offset: an integer is a dword, ("h", v) a word; adjacent dwords merge into one region."""
    pieces = []
    for offset in sorted(mapping):
        value = mapping[offset]
        if isinstance(value, tuple) and value[0] == "h":
            pieces.append((base + offset, struct.pack("<H", value[1] & 0xFFFF)))
        else:
            pieces.append((base + offset, struct.pack("<I", fb(value))))
    merged = []
    for address, data in pieces:
        if merged and merged[-1][0] + len(merged[-1][1]) == address:
            merged[-1] = (merged[-1][0], merged[-1][1] + data)
        else:
            merged.append((address, data))
    return merged


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(struct.pack("<I", fb(v)) for v in values))


def stubs(rets=None):
    """Every callee outside the range; rets maps the ident to its return list."""
    rets = rets or {}

    def ret(ident):
        return rets.get(ident, [0])

    return [
        Stub(0x005CABA4, args=1, ret=ret(0x005CABA4)), Stub(0x008581C5, args=1, ret=ret(0x008581C5)), Stub(0x005C2F74, args=1), Stub(0x00857E98, args=1),
        Stub(0x008171E8, regs=("ecx",)), Stub(0x007B4D18, args=1, ret=ret(0x007B4D18)),
        Stub(0x00683398, regs=("ecx",), args=5, pop=0x14, deref=[(2, 12)]), Stub(0x006821F8, regs=("ecx",), args=3, pop=12, deref=[(0, 0x30)]),
        Stub(0x0067C7D8, regs=("ecx",)), Stub(0x007AA094, regs=("ecx",)), Stub(0x0067CC34, regs=("ecx",)),
        Stub(0x0067C75C, regs=("ecx",), args=1, pop=4), Stub(0x0067D660, regs=("ecx",), args=1, pop=4),
        Stub(0x007B51C4), Stub(0x007B8980, regs=("ecx",)), Stub(0x0067D488, args=4), Stub(0x008144B0, args=5),
        Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x0052DDAC, regs=("ecx",), args=2, pop=8), Stub(0x0052D584, regs=("ecx",), args=2, pop=8),
        Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x00829CC8, regs=("ecx",)),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x0082E1E8, args=1), Stub(0x0082FA9C), Stub(0x0082FAAC), Stub(0x00830B08, args=1), Stub(0x0082D6FC, args=2), Stub(0x0082D710, args=1, deref=[(0, 16)]),
        Stub(0x0067D5E0, regs=("ecx",)), Stub(0x007AA668, regs=("ecx",)), Stub(0x0067CCC8, regs=("ecx",)),
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x0067CC20, regs=("ecx",)), Stub(0x0067C61C, regs=("ecx",)),
        Stub(0x006A91EC, regs=("ecx",)), Stub(0x006A37B0, regs=("ecx",)), Stub(0x0061CDB0, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)),
        Stub(0x008586D6, args=4, pop=0x10), Stub(0x0048C9FC, args=1), Stub(0x004E6F8C, args=1), Stub(0x007B9DE0, regs=("ecx",)), Stub(0x007B4E84, args=1),
        Stub(FN_PART_DELETE, regs=("ecx",), args=1, pop=4), Stub(FN_FORWARD, regs=("ecx",), args=2, pop=8, ret=ret(FN_FORWARD)),
        Stub(0x006A7EE0, regs=("ecx",), args=1, pop=4, ret=ret(0x006A7EE0)), Stub(0x006A7F88, regs=("ecx",), args=1, pop=4, ret=ret(0x006A7F88)),
        Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 0x14)]),
    ]


def run(entry, size, regions, rets=None, ecx=OBJ, stack=()):
    """One scenario; every stub's return list is kept for the replay."""
    stub_list = [stub for stub in stubs(rets) if stub.ident != entry]
    extra = {}
    for stub in stub_list:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, stub_list, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00684494_pilla_blast_task.json", pilla_vectors())
    write("00684A3C_ring_blast_task.json", ring_vectors())
    write("00684C84_youlla_companion_task.json", companion_vectors())
    write("006850E8_composite_blast_task.json", composite_vectors())
    write("00685454_blast_tail_thunks.json", thunk_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# Shared render state.

BLEND = {0x034C: 0x11223344, 0x0360: 0x1000, 0x0364: 0x2000, 0x0370: 0x3000, 0x0374: 0x4000, 0x0378: 0x5000, 0x037C: 0x6000}
SAVED = {0x0500: 0xA0A0A0A0, 0x0504: 0xA1A1A1A1, 0x0508: 0xA2A2A2A2, 0x050C: 0xA3A3A3A3, 0x0510: 0xA4A4A4A4, 0x0514: 0xA5A5A5A5, 0x0518: 0xA6A6A6A6}


def blend_regions(flags=0x11223344):
    """The blend globals at 0x00AF0340 and the save area at 0x00AAB000 (offsets 0x500..0x518)."""
    blend = dict(BLEND)
    blend[0x034C] = flags
    return cells(0x00AF0000, blend) + cells(0x00AAB000, SAVED)


# ----------------------------------------------------------------------------------------------------------------------
# The Pilla blast task.

def pilla_cells(timer=10, active=1, state=0, frame_word=0x10, slot=0x1234, counter=0, fade_color=0x77, extra=None):
    """The Pilla blast task's cells."""
    mapping = {0x24: 0x2468, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000, 0xA4: ENTITY + 0x100, 0x150: 0x5150, 0x17C: ("h", slot), 0x180: fade_color,
               0x184: 0x66, 0x188: 0x67, 0x18C: 0x68, 0x194: counter, 0x1A4: active, 0x1A8: timer, 0xB8: ("h", state), 0x14C: ("h", frame_word),
               0x198: ("h", 0xABCD)}
    mapping.update(extra or {})
    return cells(OBJ, mapping)


def owner_regions(owners):
    """The word at +0x1C of each owner record."""
    return [(owner + 0x1C, struct.pack("<H", 0x4000 + index)) for index, owner in enumerate(owners) if owner]


def pilla_update(after, active=1, state=0, owners=(0, 0x40320000, 0, 0x40320100), flags=0x100000, entity=True, alloc=BLOCK, frame_word=0x10, fade_color=0x77,
                 counter=0, rets=None):
    """One update vector whose timer reaches `after` (the stored timer is after - 1)."""
    prev = (after - 1) & 0xFFFFFFFF
    regions = pilla_cells(timer=prev, active=active, state=state, frame_word=frame_word, counter=counter, fade_color=fade_color)
    regions += [image_region(0x0093C4B8, 0x70)] + cells(0x00AAD000, {0x6E0 + 4 * i: (owners[i] if i < len(owners) else 0) for i in range(16)})
    regions += cells(ENTITY + 0x100, {0x18: flags}) + owner_regions(sorted(o for o in set(owners) if o))
    regions += cells(ENTITY, {0x38: 10.5, 0x3C: 20.25, 0x40: 30.125})
    regions += [image_region(0x009CB8E0, 0x90)]
    values = {0x007B4D18: [ENTITY if entity else 0], 0x005CABA4: [alloc]}
    values.update(rets or {})
    return run(0x00684494, 692, regions, values)


def pilla_vectors():
    """0x00684494..0x006849FF: the update, the shockwave spawn, the draw, the tuning initializer and the archive loader."""
    vectors = []
    for after in (1, 2, 49, 51, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 109, 110, 111, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0, 0x7FFFFFFE):
        vectors.append(pilla_update(after))
    for after in (80, 110):
        vectors.append(pilla_update(after, active=0))
    # The wrap: timer reaches 50 while idle (start, entity present or missing, allocation works or not) and while running.
    for entity in (True, False):
        for alloc in (BLOCK, 0):
            vectors.append(pilla_update(0x32, active=0, entity=entity, alloc=alloc))
    vectors.append(pilla_update(0x32, active=0, state=1))
    vectors.append(pilla_update(0x32, active=0, frame_word=0xFFF5))
    for active, state in ((1, 1), (1, 0), (1, 0xFFFF), (2, 1), (1, 2), (0xFFFFFFFF, 1)):
        vectors.append(pilla_update(0x32, active=active, state=state))
    # The collider pass: the flag bit, the owner table and the sound.
    for flags in (0x100000, 0, 0xFFEFFFFF, 0xFFFFFFFF):
        vectors.append(pilla_update(110, flags=flags))
    for owners in ((0,) * 16, (0x40320000,) * 16, (0x40320000, 0x40320100) * 8, (0,) * 15 + (0x40320100,)):
        vectors.append(pilla_update(110, owners=owners))
    for frame_word in (0, 0xF1, 0xFFFF, 0x0100):
        vectors.append(pilla_update(40, frame_word=frame_word))
    # The shockwave spawn on its own.
    for counter in (0, 1, 2, 3, 0xFFFFFFFF):
        for alloc in (BLOCK, 0):
            if counter not in (0, 0xFFFFFFFF) and alloc == 0:
                continue
            regions = pilla_cells(counter=counter) + [image_region(0x009CB8C0, 0xA0)]
            vectors.append(run(0x00684748, 267, regions, {0x005CABA4: [alloc]}))
    for position in ((NAN, NAN), (INF, NINF), (0x80000000, 0x7F7FFFFF)):
        regions = pilla_cells(counter=1, extra={0x38: position[0], 0x40: position[1]}) + [image_region(0x009CB8C0, 0xA0)]
        vectors.append(run(0x00684748, 267, regions, {0x005CABA4: [BLOCK]}))
    # The draw.
    archive = 0x40800000
    for active in (0, 1, 0xFFFFFFFF):
        for word in (0x10, 0, 0xFFFF, 0x8000, 0x7FFF):
            if active != 1 and word != 0x10:
                continue
            regions = pilla_cells(active=active, frame_word=word) + cells(0x00A90000, {0x56C: archive}) + blend_regions()
            vectors.append(run(0x00684854, 314, regions))
    vectors.append(run(0x00684854, 314, pilla_cells(active=1) + cells(0x00A90000, {0x56C: 0}) + blend_regions(flags=0xFFFFFFFF)))
    vectors.append(run(0x00684854, 314, pilla_cells(active=1, extra={0x38: NAN, 0x3C: INF, 0x40: NINF, 0x60: 0xFFFFFFFF}) + cells(0x00A90000, {0x56C: archive}) + blend_regions(0)))
    vectors.append(run(0x00684990, 31, [words(0x00A90560, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE)]))
    # The archive loader.
    for alloc in (BLOCK, 0):
        regions = [words(0x00A9049C, ASSETS)] + cells(0x00A90000, {0x56C: 0xEEEEEEEE}) + [words(ASSETS + 0x42C, ASSET_ROOT), words(ASSET_ROOT + 8, ASSET_ENTRY),
                                                                                            words(ASSET_ENTRY + 0x2C, 0x00ABCDEF)]
        vectors.append(run(0x006849B0, 138, regions, {0x008581C5: [alloc]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The blast ring task.

def ring_cells(angle=0x1000, followed=0):
    """The ring task's cells."""
    return cells(OBJ, {0x24: 0x2468, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: angle, 0x90: 0x9090, 0x94: 0x9494, 0x98: 0x9898, 0x9C: 0x9C9C})


def ring_vectors():
    """0x00684A3C..0x00684C63: the destructors, the spin step, the draw and the tuning initializer."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x00684A3C, 33, cells(OBJ, {0: 0xEEEEEEEE}), stack=[flags]))
    vectors.append(run(0x00684A60, 77, cells(OBJ, {0: 0xEEEEEEEE})))
    for angle in (0, 1, 0xFFFFFF4A, 0xFFFFFF49, 0x7FFFFFFF, 0x7FFFFF4A, 0x80000000, 0x10000):
        vectors.append(run(0x00684BA4, 12, cells(OBJ, {0x60: angle})))
    for angle in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0xFFFFFFFD, 0x7FFFFFFF, 0x80000000, 0x80000001, 0x10000, 0xB6, 0x12345678):
        for follow in (0, 1):
            if follow and angle not in (0, 0xFFFFFFFD, 0x7FFFFFFF):
                continue
            followed = [words(0x00A48A54, FOLLOWED if follow else 0)]
            if follow:
                followed += cells(FOLLOWED, {0x178: 0x11111111, 0x180: 0x22222222})
            vectors.append(run(0x00684BB0, 177, ring_cells(angle) + followed))
    vectors.append(run(0x00684C64, 31, [words(0x00A90574, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE)]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The Youlla companion task.

def companion_cells(counter=10, started=0, state=0, frame_word=0x10, fade=0.5, extra=None):
    """The companion task's cells."""
    mapping = {0x24: 0x2468, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000, 0x184: fade, 0x188: 0x1188, 0x18C: 0x118C, 0x190: 0x1190, 0x194: ("h", 0xABCD), 0x1A0: started, 0x1A4: counter,
               0xB8: ("h", state), 0x14C: ("h", frame_word), 0x08: ("h", 0x1234)}
    mapping.update(extra or {})
    return cells(OBJ, mapping)


def companion_update(counter, started=1, state=0, fade=0.5, frame_word=0x10):
    """One update vector."""
    regions = companion_cells(counter=counter, started=started, state=state, fade=fade, frame_word=frame_word) + [image_region(0x0093C510, 0x14)]
    return run(0x00684EA4, 269, regions)


def companion_vectors():
    """0x00684C84..0x00685123: the destructors, the global clear, the update and the draw."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x00684C84, 33, cells(OBJ, {0: 0xEEEEEEEE}), stack=[flags]))
    vectors.append(run(0x00684CA8, 92, cells(OBJ, {0: 0xEEEEEEEE})))
    vectors.append(run(0x00684D04, 11, [words(0x00A90584, 0xEEEEEEEE)]))
    for counter in (0, 1, 49, 0x32, 51, 98, 99, 100, 101, 114, 115, 116, 117, 120, 121, 122, 123, 124, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        vectors.append(companion_update(counter))
    for started in (0, 1, 7):
        vectors.append(companion_update(0x32, started=started))
    for state in (0, 1, 2, 0xFFFF, 0x8001):
        vectors.append(companion_update(100, state=state))
    for fade in (0.5, -0.5, -0.99, -1.0, -1.0000001, -2.0, 0.0, 0x80000000, NAN, INF, NINF, 1e30):
        vectors.append(companion_update(116, fade=fade))
        vectors.append(companion_update(120, fade=fade))
    vectors.append(companion_update(115, fade=-0.5))
    for frame_word in (0, 0xF1, 0xFFFF, 0x0100, 0x00F0):
        vectors.append(companion_update(40, frame_word=frame_word))
    for started in (0, 1, 0xFFFFFFFF):
        vectors.append(run(0x00684FB4, 307, companion_cells(started=started) + blend_regions()))
    vectors.append(run(0x00684FB4, 307, companion_cells(started=1, extra={0x38: NAN, 0x60: 0xFFFFFFFF}) + blend_regions(flags=0xFFFFFFFF)))
    vectors.append(run(0x00684FB4, 307, companion_cells(started=1) + blend_regions(flags=0)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The composite blast task.

def composite_cells(part=PART, held_a=HELD_A, held_b=HELD_B, slot=0x0003):
    """The composite task's cells (the offsets the destructor touches)."""
    return cells(OBJ, {0x00: 0xEEEEEEEE, 0x1C: ("h", slot), 0x34C: 0xEEEEEEEE, 0x380: 0xEEEEEEEE, 0x38C: part, 0x620: held_b, 0x71C: 0xEEEEEEEE, 0xDF4: held_a})


def composite_world(part=PART, held_a=HELD_A, held_b=HELD_B, slot=0x0003):
    """The composite task, the part and its vtable, the held tasks and the entity slot table."""
    regions = composite_cells(part, held_a, held_b, slot) + [words(PART_VTABLE, 0xEEEEEEEE, FN_PART_DELETE), words(PART, PART_VTABLE)]
    regions += [(held_a + 8, struct.pack("<H", 0x1234))] if held_a else []
    regions += [(held_b + 8, struct.pack("<H", 0x4321))] if held_b else []
    regions += [words(0x00A94250, 0x11111111, 0x22222222, 0x33333333, 0x44444444, 0x55555555, 0x66666666, 0x77777777, 0x88888888)]
    return regions


def composite_vectors():
    """0x006850E8..0x00685453: the array destructor, the composite destructors and releases and the member destructors."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x006850E8, 104, [words(OBJ, 0xEEEEEEEE)], stack=[flags]))
    for flags in (0, 1, 2, 3):
        vectors.append(run(0x00685150, 33, composite_world(), stack=[flags]))
    for part in (PART, 0):
        for held_a in (HELD_A, 0):
            for held_b in (HELD_B, 0):
                vectors.append(run(0x00685174, 379, composite_world(part, held_a, held_b)))
    for slot in (0, 1, 2, 5):
        vectors.append(run(0x00685174, 379, composite_world(slot=slot)))
    for part in (PART, 0):
        vectors.append(run(0x00685300, 18, composite_world(part)))
    vectors.append(run(0x00685314, 20, composite_world()))
    for held in (1, 0):
        vectors.append(run(0x00685328, 34, composite_world(held_a=HELD_A if held else 0)))
        vectors.append(run(0x0068534C, 34, composite_world(held_b=HELD_B if held else 0)))
    for slot in (0, 1, 4):
        vectors.append(run(0x00685370, 34, composite_world(slot=slot)))
    vectors.append(run(0x006852F0, 7, [words(OBJ, 0xEEEEEEEE)]))
    vectors.append(run(0x006852F8, 7, [words(OBJ, 0xEEEEEEEE)]))
    vectors.append(run(0x00685394, 7, [words(OBJ, 0xEEEEEEEE)]))
    for entry, size in ((0x0068539C, 27), (0x0068541C, 27), (0x00685438, 27), (0x006853B8, 100)):
        for flags in (0, 1, 2, 3, 0x80000001):
            vectors.append(run(entry, size, [words(OBJ, 0xEEEEEEEE)], stack=[flags]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The thunks and the message sender.

def thunk_vectors():
    """0x00685454..0x006854A7 and 0x006854A8: the slot forwarder, the fade thunks, the flag clear and the message sender."""
    vectors = []
    for argument in (0, 0x12345678, 0xFFFFFFFF):
        for result in (0, 0x55):
            vectors.append(run(0x00685454, 17, [words(OBJ, VIRTUAL_VTABLE), (VIRTUAL_VTABLE + 0x10C, struct.pack("<I", FN_FORWARD))], {FN_FORWARD: [result]}, stack=[argument]))
    for argument in (0, fb(1.5), NAN, 0xFFFFFFFF):
        vectors.append(run(0x00685468, 18, [words(OBJ + 0x4E4, 0xEEEEEEEE)], {0x006A7EE0: [1]}, stack=[argument]))
        vectors.append(run(0x0068547C, 18, [words(OBJ + 0x4E4, 0xEEEEEEEE)], {0x006A7F88: [0xAA]}, stack=[argument]))
    for value in (0xFFFFFFFF, 0x4000, 0, 0x12345678, 0xFFFFBFFF, 0x80004000):
        vectors.append(run(0x00685490, 22, cells(OBJ, {0x33C: value}), stack=[OBJ]))
    for state in (2, 0, 1, 0xFFFF, 0x8002, 0x0002):
        for argument in (0x12345, 0xFFFF0000, 0xFFFFFFFF) if state in (0, 1) else (0x12345,):
            regions = cells(OBJ, {0x1C: ("h", 0x3A3B), 0x32C: ("h", state), 0x38: 1.5, 0x40: 3.25})
            vectors.append(run(0x006854A8, 105, regions, ecx=OBJ, stack=[argument]))
    vectors.append(run(0x006854A8, 105, cells(OBJ, {0x1C: ("h", 0x3A3B), 0x32C: ("h", 0), 0x38: NAN, 0x40: NINF}), ecx=OBJ, stack=[0x9999]))
    return vectors
