"""Batch 195, tag l: 0x006238C0..0x00625698, the mekatombo, the switch glow objects and the explosive machine objects."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from unicorn.x86_const import UC_X86_REG_EAX, UC_X86_REG_ST0  # noqa: E402
from vectors import execute, extension_read, read_extended, write  # noqa: E402
from vectors_low import (FS_BASE, FS_SENTINEL, LOG, LOG_ENTRIES, LOG_ENTRY, LOG_SIZE, STUB_PAGE, STUBS, Stub,  # noqa: E402
                         dword, fill, scenario)

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
ARCH = 0x40400000
MODEL_REC = 0x40410000
TEXTURES = 0x40420000
MOTION_REC = 0x40430000
MOTION = 0x40440000
MODEL_ROOT = 0x40450000
MODEL_INFO = 0x40460000
MODEL_CHILD = 0x40470000
PARENT = 0x40500000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def scenario_st0(read, entry, size, regions, stubs=(), ecx=0, stack=(), registers=None, **extra):
    """Like scenario, but also records the float the function leaves in st(0) as its dword ("st0")."""
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))]
    by_ident = {}
    for index, stub in enumerate(stubs):
        page = STUBS + STUB_PAGE * index
        memory.append((page, stub.code(page)))
        memory.append((stub.ident, b"\xe9" + struct.pack("<i", page - (stub.ident + 5))))
        by_ident[stub.ident & 0xFFFFFFFF] = stub
    values = dict(registers or {})
    values.setdefault("ecx", ecx)
    values.setdefault("edx", 0)
    machine, captured = execute(read, None, entry, size, stack, values, memory,
                                [(a, len(d)) for a, d in regions] + [(LOG, LOG_SIZE)], fs_base=FS_BASE, count=1000000)
    log = bytes(captured[LOG])
    calls, frame = [], {}
    for k in range(struct.unpack_from("<I", log, 0)[0]):
        raw = log[0x100 + LOG_ENTRY * k: 0x100 + LOG_ENTRY * (k + 1)]
        calls.append(by_ident[struct.unpack_from("<I", raw, 0)[0]].line(raw, frame))
    result = read_extended(extension_read(machine, UC_X86_REG_ST0))
    vector = {"entry": entry, "ecx": values["ecx"], "edx": 0, "stack": [v & 0xFFFFFFFF for v in stack]}
    vector.update(extra)
    vector["st0"] = bits(result)
    vector["eax"] = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    vector["regions"] = [[a, d.hex()] for a, d in regions]
    vector["after"] = [[a, bytes(captured[a]).hex()] for a, _ in regions]
    vector["calls"] = calls
    return vector


def archive_regions(models=1, frames=31, child=0xAB):
    """The model archive: loader entry (model root and textures), motion record and the model tree they lead to."""
    return [
        (ARCH, build(0x440, [(0x42C, MODEL_REC), (0x430, MOTION_REC)], 0x11)),
        (MODEL_REC, build(0x20, [(8, MODEL_ROOT), (0xC, TEXTURES)], 0x22)),
        (MOTION_REC, build(0x10, [(4, MOTION)], 0x33)),
        (MOTION, build(0x10, [(4, frames)], 0x44)),
        (MODEL_ROOT, build(0x20, [(4, MODEL_INFO)], 0x55)),
        (MODEL_INFO, build(0x20, [(0x14, 0x1234 + child)], 0x66)),
    ]


# ------------------------------------------------------------------------------------------------ the mekatombo

MEK_VTABLE = 0xB282D8
MEK_GLOBALS = 0x00A8ECD4
MEK_GLOBALS_SIZE = 0x28


def mek_globals(archive=0, counter=0, angle=0, seed=0x77):
    """The globals of the mekatombo functions (0xA8ECD4..0xA8ECFC)."""
    cells = [(0xA8ECE4 - MEK_GLOBALS, archive), (0xA8ECEC - MEK_GLOBALS, counter), (0xA8ECE8 - MEK_GLOBALS, angle)]
    return MEK_GLOBALS, build(MEK_GLOBALS_SIZE, cells, seed)


def mek_object(fields=(), vtable=MEK_VTABLE):
    """A mekatombo object image."""
    base = [(0x00, vtable), (0x24, 0x40510000), (0x34, 0x40520000), (0x38, ("f", 1.5)), (0x3C, ("f", -2.5)), (0x40, ("f", 8.0)),
            (0x60, 0x1234), (0x84, 5), (0x88, 7), (0xAC, 0), (0xB0, ("f", 3.25)), (0xBC, 0x40530000), (0xC0, ("f", 500.0)),
            (0xC4, 0x77), (0xEC, ("f", 2.0)), (0xF0, ("f", 0.5)), (0xF8, 0x100), (0xFC, 0x4000), (0x100, ("h", 0)),
            (0x102, ("h", 0)), (0x104, 0x2000)]
    return OBJ, build(0x110, base + list(fields))


def mek_vtable():
    """The vtable region."""
    return MEK_VTABLE, bytes(read_image(MEK_VTABLE, 0x40))


IMAGE = {}


def read_image(address, length):
    """Image bytes (the reader is set by generate)."""
    return IMAGE["read"](address, length)


def mek_stubs(paused=0, sines=(0.0,), rand=0, check=1, area=0, allocation=ARCH):
    """Every callee of the mekatombo functions."""
    return [
        Stub(0x00622F58, regs=("ecx",)), Stub(0x00623690, regs=("ecx",)), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x0061CDB0, regs=("ecx",)), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=check),
        Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=[bits(s) for s in sines]), Stub(0x008587A5, ret=rand),
        Stub(0x004F7C84, ret=paused), Stub(0x0061347C, regs=("ecx",)), Stub(0x006239EC, regs=("ecx",)),
        Stub(0x0062333C, regs=("ecx",)), Stub(0x006232B0, regs=("ecx",)), Stub(0x00623070, regs=("ecx",)),
        Stub(0x00623028, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082FAC4, regs=("ecx",)),
        Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x005C2F74, args=1), Stub(0x008581C5, args=1, ret=allocation), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x0060895C, args=6, deref=[(5, 14)]),
    ]


def mek_extra(paused=0, sines=(0.0,), rand=0, check=1, area=0, allocation=ARCH):
    """The values the test host replays."""
    return {"paused": paused, "sines": [bits(s) for s in sines], "rand": rand, "check": check, "allocation": allocation}


def mekatombo_vectors(read):
    """Every function of the mekatombo."""
    vectors = []

    def run(entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), **kw):
        regions = [obj or mek_object(), mek_vtable(), globals_ or mek_globals()] + list(extra_regions)
        return scenario(read, entry, size, regions, mek_stubs(**kw), ecx=ecx, stack=stack, registers=dict(FPU), **mek_extra(**kw))

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x006238C0, 33, stack=[flags]))
    vectors.append(run(0x006238E4, 77))

    # The node callback: counts calls, rotating on the seventh.
    for counter, angle in ((0, 0x1111), (5, 0x2222), (6, 0x3333), (6, 0), (7, 0x4444), (0xFFFFFFFF, 5), (0x80000000, 5)):
        vectors.append(run(0x00623934, 39, globals_=mek_globals(counter=counter, angle=angle)))

    # The update.
    for paused in (1, 0, 2, 0xFFFFFFFF):
        for state in (0, 1, 2, 3, 4, 0xFFFFFFFF):
            if paused != 0 and state not in (0, 2):
                continue
            obj = mek_object([(0xAC, state), (0xFC, 0x12345678), (0xF8, 0x1000), (0xEC, ("f", 3.5))])
            vectors.append(run(0x0062395C, 141, obj=obj, paused=paused, sines=(0.75,)))
    for sine, amp in ((-0.5, 2.0), (0.0, 1.5), (1.0, -2.25), (float("inf"), 0.0), (0.333333343267, 7.1)):
        obj = mek_object([(0xEC, ("f", amp)), (0xFC, 0xFFFFFFF0), (0xF8, 0x20)])
        vectors.append(run(0x0062395C, 141, obj=obj, paused=0, sines=(sine,)))

    # The draw.
    for check in (0, 1, 5, 0xFFFFFFFF):
        for turn in (0, 2, 3, 4, 5, 0xFFFF, 0x8000):
            if check == 0 and turn not in (0, 3):
                continue
            obj = mek_object([(0x100, ("h", turn)), (0x60, 0x20000), (0x104, 0x5000)])
            vectors.append(run(0x00623C64, 178, obj=obj, check=check))
    vectors.append(run(0x00623C64, 178, obj=mek_object([(0x100, ("h", 4)), (0x60, 0x100), (0x104, 0x20000), (0xB0, 0x7FC00000),
                                                          (0xF0, 0x80000000)]), check=7))

    # The archive release.
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(run(0x00623D18, 30, globals_=mek_globals(archive=archive)))

    # The constructor.
    for amp_param, rate_param, frames, rand, sine in (
            (5, 7, 31, 0, 0.5), (0, 0, 1, 32767, -0.25), (-3, 7, 0, 16384, 1.0), (100, 100, 0xFFFFFFFF, 1, 0.125),
            (0x7FFFFFFF, 1, 0x80000000, 5, 3.0), (-10, -10, 0x80000001, 2, -3.0), (-10, 30000, 7, 300, 0.1),
            (1, 0x80000000, 12, 20000, 0.875), (-100000, 3, 60, 77, 2.5), (1000000, 1000000, 61, 9999, 0.0)):
        regions = archive_regions(frames=frames)
        obj = mek_object([(0x84, amp_param), (0x88, rate_param), (0xAC, 9), (0x100, ("h", 7)), (0x102, ("h", 8)), (0x104, 99)],
                         vtable=0xDEADBEEF)
        vectors.append(run(0x00623DB0, 447, obj=obj, stack=[0x40800000 + frames % 0x100], globals_=mek_globals(archive=ARCH),
                           extra_regions=regions + [(0x9C567C, bytes(read(0x9C567C, 4)))], rand=rand, sines=(sine,)))
    # The sign bit of the frame count is read from the same dword as the count.
    vectors.append(run(0x00623F70, 121))

    # The loader.
    zero_page = [(0, build(0x1000, [(0x42C, MODEL_REC), (0x430, MOTION_REC)], 0x99))]
    for archive in (ARCH, 0):
        regions = archive_regions() if archive else archive_regions()
        extra = regions + (zero_page if not archive else [])
        vectors.append(run(0x00623FEC, 255, globals_=mek_globals(archive=0x11112222, counter=7, angle=9), extra_regions=extra,
                           allocation=archive))
    return vectors


# ------------------------------------------------------------------------------------------------ the switch glow object

GLOW_VTABLE = 0xB28400
MARK = 0x40220000
GLOW_MODEL = 0x40600000
GLOW_FIRST = 0x40610000
GLOW_SECOND = 0x40620000
AREA_RECORDS = {0xA8EE14: 0x40630000, 0xA8EE28: 0x40631000, 0xA8EE60: 0x40632000}
AREA_ARCHIVES = {0xA8EE18: 0x40640000, 0xA8EE2C: 0x40641000, 0xA8EE64: 0x40642000}
GLOW_STEP = 0xA8ECF4
RENDER_FLAGS = 0xAF034C
SAVED_FLAGS = 0xAAB518


def glow_object(fields=(), vtable=GLOW_VTABLE):
    """A switch glow object image."""
    base = [(0x00, vtable), (0x08, ("h", 0x0100)), (0x24, 0x40510000), (0x30, 0xFFFFFFFF), (0x34, GLOW_MODEL), (0x38, ("f", 1.5)),
            (0x3C, ("f", -2.5)), (0x40, ("f", 8.0)), (0x5C, 0x1111), (0x60, 0x2222), (0x64, 0x3333), (0x68, ("f", 1.0)),
            (0x6C, ("f", 2.0)), (0x70, ("f", 3.0)), (0x84, 5), (0x88, 0x00030004), (0x8C, 0x00010002), (0x90, 0x40520000),
            (0x94, 0x40530000), (0x98, ("h", 5)), (0x9A, ("h", 0)), (0x9C, ("f", 1.0)), (0xA0, ("f", 0.5)), (0xA4, ("f", 0.25)),
            (0xA8, ("f", 0.75)), (0xAC, ("f", 0.5)), (0xB0, ("f", -0.3)), (0xB4, ("f", 0.125)), (0xB8, 1), (0xBC, 3), (0xC0, 2),
            (0xC4, 0), (0xC8, 30), (0xCC, 0x1000), (0xD0, 0)]
    return OBJ, build(0x110, base + list(fields))


def glow_regions(read, mark=(), step=0xBCBF258C, render=0x1234):
    """The vtable, the globals, the model tree and the marker every glow vector needs."""
    cells = [(address - 0xA8EE14, value) for address, value in list(AREA_RECORDS.items()) + list(AREA_ARCHIVES.items())]
    return [
        (GLOW_VTABLE, bytes(read(GLOW_VTABLE, 0x40))), (0xA8EE14, build(0x54, cells, 0x66)), (GLOW_STEP, dword(step)),
        (RENDER_FLAGS, dword(render)), (SAVED_FLAGS, dword(0xA5A5A5A5)), (0x9FF9B0, bytes(read(0x9FF9B0, 0x10))),
        (0x9C5680, bytes(read(0x9C5680, 8))),
        (GLOW_MODEL, build(0x40, [(4, 0x40540000), (0x2C, GLOW_FIRST)], 0x31)),
        (GLOW_FIRST, build(0x40, [(4, 0x40550000), (8, ("f", 1.0)), (0xC, ("f", 2.0)), (0x10, ("f", 3.0)), (0x2C, GLOW_SECOND)], 0x32)),
        (GLOW_SECOND, build(0x40, [(4, 0x40560000), (8, ("f", 4.0)), (0xC, ("f", 5.0)), (0x10, ("f", 6.0))], 0x33)),
        (MARK, build(0x30, [(8, ("h", 0x0200)), (0x1C, 0x77), (0x20, 0x99)] + list(mark), 0x34)),
    ] + [(address, build(8, [(0, 0x40000000 + address), (4, 0x50000000 + address)], 0x35)) for address in AREA_RECORDS.values()]


def glow_stubs(paused=0, switch=0, area=0, check=1, allocation=MARK, models=(0xA1A10001,)):
    """Every callee of the glow object and marker functions."""
    return [
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x004F7C84, ret=paused), Stub(0x00816EEC, args=1, ret=switch),
        Stub(0x00807AC0, ret=area), Stub(0x00814298, args=4), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models)),
        Stub(0x0081A9B8, args=1), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082DF5C, regs=("ecx", "edx"), args=2, pop=8), Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x008321D8, args=1), Stub(0x0082D710, args=1, deref=[(0, 16)]),
        Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x005C2F74, args=1), Stub(0x008171E8, regs=("ecx",)),
        Stub(0x005CABA4, args=1, ret=allocation), Stub(0x008193CC, regs=("ecx",), args=1, pop=4),
    ]


def glow_extra(paused=0, switch=0, area=0, check=1, allocation=MARK, models=(0xA1A10001,)):
    """The values the test host replays."""
    return {"paused": paused, "switch": switch, "area": area, "check": check, "allocation": allocation, "models": list(models)}


def glow_vectors(read):
    """Every function of the switch glow object and its marker."""
    vectors = []

    def run(entry, size, obj=None, ecx=OBJ, stack=(), mark=(), step=0xBCBF258C, **kw):
        regions = [obj or glow_object()] + glow_regions(read, mark, step)
        vectors.append(scenario(read, entry, size, regions, glow_stubs(**kw), ecx=ecx, stack=stack, registers=dict(FPU), **glow_extra(**kw)))

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        run(0x006240EC, 33, stack=[flags])
        run(0x00624160, 33, stack=[flags])
    run(0x00624110, 77)
    run(0x00624184, 77)
    run(0x006249E0, 11)

    # The constructor and the spawn parameter decoder.
    for area in (0, 3, 16, 23, 0xFFFFFFFF):
        for spawn_word, mode, sound in ((5, 0x00030004, 0x00010002), (0x100, 0, 0), (0xFF, 0xFFFFFFFF, 0xFFFFFFFF)):
            obj = glow_object([(0x84, spawn_word), (0x88, mode), (0x8C, sound), (0x98, ("h", 0x4444)), (0x9A, ("h", 0x5555)), (0xCC, 77)],
                              vtable=0xDEADBEEF)
            run(0x00624250, 207, obj=obj, stack=[0x40700000, 0x40710000], area=area, switch=1, models=(0xA1A10007,))
    for area in range(0, 0x26):
        for spawn_word, mode, sound in ((5, 0x00030004, 0x00010002), (0x1FF, 0x12345678, 0x00020007), (0x1, 0, 0x0001FFFF)):
            if area not in (16, 17, 23, 3, 1) and (spawn_word, mode) != (5, 0x00030004):
                continue
            obj = glow_object([(0x84, spawn_word), (0x88, mode), (0x8C, sound), (0xD0, 9)])
            run(0x00624320, 500, obj=obj, area=area, switch=0x101 if area & 1 else 0, models=(0xA1A10000 + area,))

    # The draw.
    for check in (0, 1, 7, 0xFFFFFFFF):
        for state in (0, 1, 2):
            for turn in (0, 1):
                if check == 0 and (state or turn):
                    continue
                run(0x00624514, 276, obj=glow_object([(0x9A, ("h", state)), (0xD0, turn)]), check=check)
    run(0x00624514, 276, obj=glow_object([(0x34, 0)]))
    run(0x00624514, 276, obj=glow_object([(0x24, 0)]))
    run(0x00624514, 276, obj=glow_object([(0x34, 0), (0x24, 0)]))

    # The update: the switch flag, the marker spawn, then the slide, fade and turn steps.
    for paused in (0, 1, 2):
        for switch_id in (5, 0x100):
            for state in (0, 1):
                for flag in (0, 1, 2, 0x101):
                    for mode in (0, 1, 2):
                        if paused != 0 and (mode != 0 or flag == 2):
                            continue
                        if switch_id != 5 and (mode or flag not in (0, 1) or paused):
                            continue
                        run(0x00624628, 581, obj=glow_object([(0x98, ("h", switch_id)), (0x9A, ("h", state)), (0xC4, mode)]),
                            paused=paused, switch=flag)
    run(0x00624628, 581, obj=glow_object([(0x98, ("h", 5)), (0x9A, ("h", 0)), (0xC4, 0)]), switch=1, allocation=0)
    run(0x00624628, 581, obj=glow_object([(0x98, ("h", 5)), (0x9A, ("h", 1)), (0xC4, 0), (0xC0, 3), (0xC8, 0)]), switch=0)
    for state in (0, 1):
        for height in (-0.3, -0.0233, 0.0, 0.5, -0.69, -0.7, float("nan"), float("-inf")):
            for fade, direction, turn in ((0.5, 1, 0x1000), (0.95, 1, 0), (0.0, 0, 5), (0.05, 0, 0x2000), (float("nan"), 1, 0x2001),
                                          (0.9, 1, -5), (0.2, 0, 0x334)):
                run(0x00624628, 581, obj=glow_object([(0x98, ("h", 0x200)), (0x9A, ("h", state)), (0xB0, ("f", height)),
                                                       (0xA0, ("f", fade)), (0xB8, direction), (0xCC, turn)]))
    for step in (0x00000000, 0x3F800000, 0xBF800000, 0x7FC00000):
        for height, state in ((-0.3, 0), (-0.69, 1), (0.1, 1), (-0.5, 0)):
            run(0x00624628, 581, obj=glow_object([(0x98, ("h", 0x200)), (0x9A, ("h", state)), (0xB0, ("f", height))]), step=step)

    # The sound marker.
    for kind in range(0, 9):
        for area in (0, 0x10, 0x11, 0x12):
            if area and kind not in (3, 4):
                continue
            run(0x00624908, 178, ecx=MARK, mark=[(0x1C, kind)], area=area)
    for delay in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        for kind in (0, 3, 6):
            run(0x006249BC, 36, ecx=MARK, mark=[(0x1C, kind), (0x20, delay)], area=0x12)
    for delay in (0, 1, 0xFFFFFFFF, 0x7FFFFFFF):
        for kind in range(0, 8):
            if kind not in (0, 1, 3, 5) and delay not in (0, 0xFFFFFFFF):
                continue
            run(0x00624870, 149, ecx=MARK, mark=[(0x08, ("h", 0x0300))], stack=[OBJ, kind, delay], area=0x12)
    return vectors


# ------------------------------------------------------------------------------------------------ the explosive machine

EX_VTABLES = 0xB28668
EX_VTABLES_SIZE = 0xD8
PLAYERS = [0x40700000 + 0x1000 * k for k in range(6)]
EX_MODELS = [0x40800000 + 0x1000 * k for k in range(3)]
EX_INFOS = [0x40900000 + 0x1000 * k for k in range(3)]
EX_GLOBALS = 0xA8ED00


def ex_object(fields=()):
    """An explosive machine object image."""
    base = [(0x00, 0xB28694), (0x08, ("h", 0x0100)), (0x24, 0x40510000), (0x34, EX_MODELS[0]), (0x38, ("f", 1.5)), (0x3C, ("f", -2.5)),
            (0x40, ("f", 8.0)), (0x60, 0x1234), (0x68, ("f", 4.0)), (0x90, 0x43FA0000), (0x94, 0x77), (0x98, ("f", 30.0)),
            (0x9C, 0x40520000), (0xA0, 0x40530000), (0xA4, 0x40540000), (0xA8, 0x40550000)]
    return OBJ, build(0x110, base + list(fields))


def ex_regions(read, archive=ARCH, count=0, players=(), extra=(), parent=PARENT):
    """The vtables, the globals and the players every explosive machine vector needs."""
    regions = [
        (EX_VTABLES, bytes(read(EX_VTABLES, EX_VTABLES_SIZE))), (0x9C56C0, bytes(read(0x9C56C0, 0x10))),
        (0xACA350, dword(parent)), (0xAAE168, dword(count)),
        (EX_GLOBALS, build(0x10, [(0xC, archive), (0, 0x11111111), (4, 0x22222222), (8, 0x33333333)], 0x77)),
    ]
    for k, flags in enumerate(players):
        regions.append((PLAYERS[k], build(0x50, [(0x30, flags), (0x38, ("f", 1.0 + k)), (0x3C, ("f", 2.0 + k)), (0x40, ("f", 3.0 + k))], 0x41 + k)))
    for k in range(3):
        regions.append((EX_MODELS[k], build(0x20, [(4, EX_INFOS[k])], 0x51)))
        regions.append((EX_INFOS[k], build(0x20, [(0x14, 0xD0D00000 + k)], 0x52)))
    return regions + list(extra)


def ex_stubs(check=1, players=(), distances=(0.0,), allocations=(0x40A00000, 0x40A10000), models=None, textures=None, allocation=ARCH):
    """Every callee of the explosive machine functions."""
    models = models or [EX_MODELS[0], 0xA1A10001, 0xA1A10002]
    textures = textures or [0xB2B20001, 0xB2B20002, 0xB2B20003]
    return [
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models)),
        Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=list(textures)), Stub(0x0068D5A8, args=1, ret=list(players) or [0]),
        Stub(0x007A9180, args=2, st0=True, ret=[bits(d) for d in distances], deref=[(0, 12), (1, 12)]),
        Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
        Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x00831758, regs=("ecx",)),
        Stub(0x006131F4, regs=("ecx",)), Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x008581C5, args=1, ret=allocation), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x005C2F74, args=1),
        Stub(0x005CABA4, args=1, ret=list(allocations)),
    ]


def ex_extra(check=1, players=(), distances=(0.0,), allocations=(0x40A00000, 0x40A10000), models=None, textures=None, allocation=ARCH):
    """The values the test host replays."""
    return {"check": check, "players": list(players) or [0], "distances": [bits(d) for d in distances], "allocations": list(allocations),
            "models": models or [EX_MODELS[0], 0xA1A10001, 0xA1A10002], "textures": textures or [0xB2B20001, 0xB2B20002, 0xB2B20003],
            "allocation": allocation}


def explosive_vectors(read):
    """Every function of the explosive machine objects and the switch map object."""
    vectors = []

    def run(entry, size, obj=None, ecx=OBJ, stack=(), regions=None, **kw):
        regs = [obj or ex_object()] + (regions if regions is not None else ex_regions(read))
        vectors.append(scenario(read, entry, size, regs, ex_stubs(**kw), ecx=ecx, stack=stack, registers=dict(FPU), **ex_extra(**kw)))

    # The destructors.
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        for entry in (0x006249EC, 0x00624A6C, 0x00624B6C, 0x00624C04):
            run(entry, 126 if entry == 0x006249EC else 33, stack=[flags])
        run(0x006255DC, 33, stack=[flags])
    for entry in (0x00624A90, 0x00624B90, 0x00624C28):
        run(entry, 115)
    run(0x00625600, 77)

    # The draw.
    for check in (0, 1, 5, 0xFFFFFFFF):
        run(0x00624C9C, 72, check=check)

    # The update.
    for count in (0, 1, 3, 0xFFFFFFFF, 0x80000000):
        for players, flags in (((PLAYERS[0], PLAYERS[1], PLAYERS[2]), (0, 0, 0)), ((0, PLAYERS[1], PLAYERS[2]), (0, 0x800, 0)),
                               ((PLAYERS[0], PLAYERS[1], 0), (0x800, 0x801, 0))):
            for distances in ((900.0,), (900.1, 1.0, 5000.0), (1e9, 1e9, 1e9), (float("nan"),) * 3, (-1.0,)):
                if count not in (3, 1) and (distances != (900.0,) or players[1] != PLAYERS[1]):
                    continue
                run(0x00624CE4, 720, regions=ex_regions(read, count=count, players=flags), players=players, distances=distances)
    for allocations in ((0, 0), (0x40A00000, 0), (0, 0x40A10000), (0x40A00000, 0x40A10000)):
        run(0x00624CE4, 720, regions=ex_regions(read, count=2, players=(0, 0)), players=(PLAYERS[0],), distances=(100.0,),
            allocations=allocations)
    for radius in (0.0, 1.0, -5.0, 4e9, float("nan")):
        run(0x00624CE4, 720, obj=ex_object([(0x98, ("f", radius))]), regions=ex_regions(read, count=1, players=(0,)),
            players=(PLAYERS[0],), distances=(25.0,))

    # The archive release and the loader.
    for archive in (0, ARCH, 0xFFFFFFFF):
        run(0x00624FB4, 30, regions=ex_regions(read, archive=archive))
    run(0x00625538, 31)
    for allocation in (ARCH, 0):
        run(0x00625558, 131, regions=ex_regions(read, archive=0x12345678), allocation=allocation)

    # The three constructors.
    for entry in (0x0062504C, 0x00625218, 0x006253E4):
        for scale, parent, argument in ((4.0, PARENT, 0x40800000), (-30.0, 0, 7), (0.0, 0xFFFFFFFF, 0xFFFFFFFF), (1e30, 5, 0),
                                        (float("nan"), 6, 1), (0.1, 7, 2)):
            obj = ex_object([(0x00, 0xDEADBEEF), (0x68, ("f", scale)), (0x98, 0x1234), (0x9C, 0x1111), (0xA0, 0x2222), (0xA4, 0x3333)])
            run(entry, 339, obj=obj, stack=[argument], regions=ex_regions(read, archive=0xA8000000 + (entry & 0xFFFF), parent=parent))

    # The switch map object.
    for argument in (0, 0x40800000, 0xFFFFFFFF):
        run(0x00625658, 62, obj=ex_object([(0xAC, 5), (0xC8, 6), (0xCC, 7), (0xD0, 8), (0xD4, 9)]), stack=[argument])
    vectors.append(scenario_st0(read, 0x00625650, 7, [(OBJ, build(0x20))], registers=dict(FPU)))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("006238C0_mekatombo.json", mekatombo_vectors(read))
    glow = glow_vectors(read)
    write("006240EC_glow_switch.json", [v for v in glow if v["entry"] not in (0x00624320, 0x00624628)])
    write("00624320_glow_decoder.json", [v for v in glow if v["entry"] == 0x00624320])
    write("00624628_glow_update.json", [v for v in glow if v["entry"] == 0x00624628])
    explosive = explosive_vectors(read)
    write("006249EC_explosive_machine.json", [v for v in explosive if v["entry"] != 0x00624CE4])
    write("00624CE4_explosive_update.json", [v for v in explosive if v["entry"] == 0x00624CE4])
