"""Batch 203, tag aj: 0x0063EBBC..0x0063FCBC, the seabed turigane, the bm_o_vs2 sign variants and the bm_o_vs2 hit counter object."""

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
ATT = 0x40220000
LINK = 0x40230000
TABLE = 0x40800000
MODEL = 0x40500000
NODE = 0x40510000
INST = 0x40300000
INST_VT = 0x40310000
MSG = 0x40320000
IMAGE = {}
NAN = float("nan")
INF = float("inf")


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def image_bytes(address, length):
    """Bytes of the original image."""
    return bytes(IMAGE["read"](address, length))


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value): int (dword), ("h", int), ("f", float) or bytes."""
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


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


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


def go(entry, size, regions, stubs, returns, ecx=OBJ, stack=(), st0=False):
    """One vector; returns maps a stub address to its successive eax values and is recorded under that stub's name in the vector."""
    stubs = [Stub(s.ident, s.args, s.regs, returns.get(s.ident, s.ret), s.pop, s.deref, st0=s.st0) for s in stubs]
    extra = {f"r{ident:08X}": list(values) for ident, values in returns.items()}
    run = scenario_st0 if st0 else scenario
    return run(read=IMAGE["read"], entry=entry, size=size, regions=regions, stubs=stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# ---------------------------------------------------------------------------------------------------------- seabed turigane (vtable 0xB2DF80)

T_VT = 0xB2DF80
T_GLOBALS = 0xA8F240
T_SLOT15C = 0xB2DF80 + 0x15C


def t_object(*fields):
    """A turigane object image (0x370 bytes)."""
    return OBJ, build(0x370, [(0, T_VT), (4, 0x11223344), h(8, 0x1230), (0x30, 0x00000012), h(0x32C, 1),
                              h(0x32E, 0), (0x340, 0x5555), (0x344, 7), (0x348, 0x9999), (0x34C, 0x4444), (0x354, 0), (0x360, 0x77)] + list(fields))


def t_globals(instance=INST, flag=0xAA, cleared=0xBB, animated=0xCC, textures=0x40900001, archive=0x40900002, mode=0):
    """The globals the turigane functions read: 0x00A8F240..0x00A8F254, the type name, the mode."""
    return [(T_GLOBALS, b"".join(dword(v) for v in (instance, flag, cleared, animated, textures, archive))),
            (0xA16380, dword(mode)), (0x9C6B00, dword(0xA8F258))]


def t_vtables():
    """The turigane vtable and the vtable of the prepared model instance."""
    return [(T_VT, image_bytes(T_VT, 0x170)), (INST, dword(INST_VT)), (INST_VT, dword(0x004067DC) + bytes(0x20))]


T_STUBS = [
    Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x0063A148, regs=("ecx",)),
    Stub(0x0063A198, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
    Stub(0x005B8610, regs=("ecx",), args=1, pop=4), Stub(0x005B8638, regs=("ecx",), args=1, pop=4), Stub(0x0063EA98, regs=("ecx",)),
    Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
    Stub(0x008148D4, args=1), Stub(0x0063E3B0, regs=("ecx",)), Stub(0x008113BC, args=1),
    Stub(0x00639E90, regs=("ecx",), args=2, pop=8, st0=True), Stub(0x00482A10), Stub(0x00506798, args=1),
    Stub(0x0063EA2C, regs=("ecx",)), Stub(0x0063E834, regs=("ecx",)), Stub(0x007BA468, regs=("ecx",), args=2, pop=8),
    Stub(0x004067DC, regs=("ecx",), args=1, pop=4),
    Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x008009DC, args=1), Stub(0x0078E9B0, args=2),
    Stub(0x0066F3D4, args=3), Stub(0x00829DE0, regs=("ecx",)), Stub(0x0082E960, args=1), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
    Stub(0x005C2F74, args=1),
]


def t_slot_stub():
    """The stub for the function vtable slot 0x15C points at."""
    return Stub(struct.unpack("<I", image_bytes(T_SLOT15C, 4))[0], regs=("ecx",))


def t_run(entry, size, obj, stack=(), globals_=None, extra_regions=(), returns=None, st0=False):
    """One turigane vector."""
    regions = [obj] + (globals_ if globals_ is not None else t_globals()) + t_vtables() + list(extra_regions)
    return go(entry, size, regions, T_STUBS + [t_slot_stub()], returns or {}, stack=stack, st0=st0)


def t_vectors():
    """The turigane destructors, constructor, message handlers, update, release and loader."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(t_run(0x0063EFF8, 33, t_object(), stack=[flags]))
    vectors.append(t_run(0x0063EBBC, 102, (OBJ, build(0x370, [(0, 0xDEADBEEF)]))))
    # The constructor.
    for parent, spawn, flags in ((0x40900011, 0x40900012, 0x12), (0, 0xFFFFFFFF, 0xFFFFFFFF), (0xFFFFFFFF, 0, 0x60040000), (1, 2, 0x80000000)):
        vectors.append(t_run(0x0063EC24, 239, t_object((0, 0xDEADBEEF), (0x30, flags)), stack=[parent, spawn],
                             returns={0x005B8610: [0x40A00001], 0x005B8638: [0x40A00002]}))
    vectors.append(t_run(0x0063EC24, 239, t_object((0, 0xDEADBEEF)), stack=[3, 4], globals_=t_globals(archive=0),
                         returns={0x005B8610: [0], 0x005B8638: [0xFFFFFFFF]}))
    # The message handler.
    for kind in (4, 3, 5, 0, 0xFFFC, 0x8004, 0x10004):
        for mode in (0, 1, 2, 0xFFFFFFFF):
            if kind not in (4, 3, 0x10004) and mode not in (1,):
                continue
            for handle in (0xFFFFFFFF, 0, 5, 0x80000000, 0x7FFFFFFF):
                if handle not in (0xFFFFFFFF, 5) and mode not in (0, 1):
                    continue
                vectors.append(t_run(0x0063ED14, 98, t_object((0x360, handle), h(8, 0x7FFE)), stack=[MSG, mode],
                                     extra_regions=[(MSG, build(0x10, [h(0, kind)]))]))
    for word in (0, 1, 0xFFFE, 0x8000):
        vectors.append(t_run(0x0063ED14, 98, t_object(h(8, word)), stack=[MSG, 1], extra_regions=[(MSG, build(0x10, [h(0, 4)]))]))
    # The linked-target write (returns a float in st0).
    for value in (0.0, 1.5, -2.25, 1e30, NAN, INF):
        vectors.append(t_run(0x0063ED78, 29, t_object(), stack=[0x1234, 0xFFFF0000], returns={0x00639E90: [bits(value)]}, st0=True))
    # The update.
    for mode in (1, 0, 2, 0xFFFFFFFF):
        vectors.append(t_run(0x0063ED98, 119, t_object(), globals_=t_globals(mode=mode), returns={0x007BA468: [1]}))
    for flag in (0, 1, 2, 0xFFFFFFFF):
        for active in (0, 1, 7):
            for target in (0, 1, 3):
                if (flag == 0 or active == 0) and target != 0:
                    continue
                vectors.append(t_run(0x0063ED98, 119, t_object((0x354, flag), h(0x32E, 0)),
                                     returns={0x00482A10: [active], 0x00506798: [target], 0x007BA468: [1], 0x0063EA2C: [0]}))
    for check in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        vectors.append(t_run(0x0063ED98, 119, t_object(h(0x32E, 1)), returns={0x007BA468: [check]}))
    for state in (0xFFFF, 0x8000, 0xFFFE, 0, 1, 2, 3, 4, 5, 0x7FFF, 0x100, 0x102):
        vectors.append(t_run(0x0063ED98, 119, t_object(h(0x32E, state)), returns={0x007BA468: [1]}))
    # The release: every combination of the three globals being set.
    for instance in (INST, 0):
        for textures in (0x40900001, 0):
            for archive in (0x40900002, 0):
                vectors.append(t_run(0x0063EE8C, 95, t_object(), globals_=t_globals(instance=instance, textures=textures, archive=archive)))
    # The loader.
    for allocation in (0x40900002, 0):
        for textures in (0x40900001, 0, 0xFFFFFFFF):
            vectors.append(t_run(0x0063EEEC, 268, t_object(), globals_=t_globals(instance=0x11112222, archive=0x33334444),
                                 returns={0x008581C5: [allocation], 0x008009DC: [textures], 0x005B8610: [0x40A00001],
                                          0x0078E9B0: [0x40A00003], 0x0066F3D4: [0x40A00004]}))
    return vectors


# ---------------------------------------------------------------------------------------------------------- bm_o_vs2 signs

S_VARIANTS = {
    1: dict(vt=0xB2E690, name=0x9C6CE8, height=0x93479C, table=0x9C6BA0, deleting=0x0063F040, dtor=0x0063F064, ctor=0x0063F74C, factory=0x0063F6D4),
    2: dict(vt=0xB2E6C0, name=0x9C6CEC, height=0x934798, table=0x9C6BCC, deleting=0x0063F140, dtor=0x0063F164, ctor=0x0063F8A8, factory=0x0063F830),
    3: dict(vt=0xB2E6F0, name=0x9C6CF0, height=0x934794, table=0x9C6BF8, deleting=0x0063F1B4, dtor=0x0063F1D8, ctor=0x0063FA04, factory=0x0063F98C),
    4: dict(vt=0xB2E720, name=0x9C6CF4, height=0x934790, table=0x9C6C24, deleting=0x0063F228, dtor=0x0063F24C, ctor=0x0063FB60, factory=0x0063FAE8),
    5: dict(vt=0xB2E750, deleting=0x0063F29C, dtor=0x0063F2C0, factory=0x0063FC44),
    6: dict(vt=0xB2E780, deleting=0x0063F310, dtor=0x0063F334),
}
S_BASE_VT = 0xB2E660
S_PARENT = 0xACA350
SPAWN_HANDLE = 0x40600000


def s_object(vtable=S_BASE_VT, *fields):
    """A sign object image (0xD0 bytes)."""
    return OBJ, build(0xD0, [(0, vtable), (4, 0x11223344), h(8, 0x1230), (0x24, 0x40A00000), (0x34, MODEL), (0x60, 0x2468), (0xC0, 0x43C80000),
                             (0xC4, 0x77), (0xC8, SPAWN_HANDLE), (0xCC, 0xABCD)] + list(fields))


def s_globals(archive=0x40900002, height=40.0, node=NODE, handle_word=0x1230):
    """The sign globals: the archive, parent, type names, height constants, the model tree and the spawn handle."""
    names = struct.pack("<5I", 0x11000001, 0x11000002, 0x11000003, 0x11000004, 0x11000005)
    heights = b"".join(struct.pack("<f", v) for v in (height, height + 1, height + 2, height + 3))
    return [(0xA8F268, dword(archive)), (S_PARENT, dword(0x77665544)), (0x9C6CE4, names + dword(0x11000006)), (0x934790, heights),
            (MODEL, build(0x20, [(4, NODE)])), (NODE, build(0x20, [f(0x14, 12.5)])),
            (SPAWN_HANDLE, build(0x10, [h(8, handle_word)]))]


def s_vtables():
    """The base and variant vtables."""
    return [(S_BASE_VT, image_bytes(S_BASE_VT, 0x180))]


S_STUBS = [
    Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x006131F4, regs=("ecx",)), Stub(0x006132E4, regs=("ecx",), args=1, pop=4),
    Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x005B8610, regs=("ecx",), args=1, pop=4), Stub(0x005B8624, regs=("ecx",), args=1, pop=4),
    Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)), Stub(0x0065F960, args=1),
    Stub(0x007BA468, regs=("ecx",), args=2, pop=8), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
    Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x00831758, regs=("ecx",)),
    Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1),
    Stub(0x0063FCBC, regs=("ecx",), args=1, pop=4),
]


def s_run(entry, size, obj, stack=(), globals_=None, returns=None, ecx=OBJ):
    """One sign vector."""
    regions = [obj] + (globals_ if globals_ is not None else s_globals()) + s_vtables()
    return go(entry, size, regions, S_STUBS, returns or {}, stack=stack, ecx=ecx)


def s_vectors():
    """The sign destructors, draw, release, constructors and factories."""
    vectors = []
    flag_values = (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF)
    for flags in flag_values:
        vectors.append(s_run(0x0063F01C, 33, s_object(), stack=[flags]))
    for handle in (SPAWN_HANDLE, 0):
        for word in (0x1230, 0xFFFF, 0, 0x8001):
            if handle == 0 and word != 0x1230:
                continue
            vectors.append(s_run(0x0063F0B4, 138, s_object(S_BASE_VT, (0xC8, handle)), globals_=s_globals(handle_word=word)))
    for number, info in S_VARIANTS.items():
        if number in (1, 3):
            for flags in flag_values:
                vectors.append(s_run(info["deleting"], 33, s_object(info["vt"]), stack=[flags]))
        else:
            for flags in (0, 1, 0xFFFFFFFE):
                vectors.append(s_run(info["deleting"], 33, s_object(info["vt"]), stack=[flags]))
        vectors.append(s_run(info["dtor"], 77, s_object(0xDEADBEEF)))
    # The draw.
    for check in (0, 1, 2, 0xFFFFFFFF):
        for vt in (0xB2E690, 0xB2E780):
            vectors.append(s_run(0x0063F660, 81, s_object(vt), returns={0x007BA468: [check]}))
    for angle in (0, 0xFFFFFFFF, 0x7FFF0000):
        vectors.append(s_run(0x0063F660, 81, s_object(S_BASE_VT, (0x60, angle), (0x24, 0x40A00007), (0x34, 0x40B00007)), returns={0x007BA468: [1]}))
    # The release.
    for archive in (0, 0x40900002, 0xFFFFFFFF):
        vectors.append(s_run(0x0063F6B4, 30, s_object(), globals_=s_globals(archive=archive)))
    # The constructors and factories.
    for number in (1, 2, 3, 4):
        info = S_VARIANTS[number]
        for spawn in (0x40900033, 0, 0xFFFFFFFF):
            for height in (40.0, -3.5, 0.0, 1e30, NAN):
                if spawn not in (0x40900033,) and height not in (40.0, NAN):
                    continue
                vectors.append(s_run(info["ctor"], 228, s_object(0xDEADBEEF), stack=[spawn], globals_=s_globals(height=height),
                                     returns={0x005B8610: [MODEL], 0x005B8624: [0x40A00005], 0x0065F960: [0x40B00006]}))
        for allocation in (OBJ, 0):
            vectors.append(s_run(info["factory"], 0x78, s_object(0xDEADBEEF), stack=[0x40900044], globals_=s_globals(),
                                 returns={0x005CABA4: [allocation], 0x005B8610: [MODEL], 0x005B8624: [0x40A00005], 0x0065F960: [0x40B00006]}))
    for allocation in (OBJ, 0):
        vectors.append(s_run(0x0063FC44, 0x78, s_object(0xDEADBEEF), stack=[0x40900044], returns={0x005CABA4: [allocation], 0x0063FCBC: [0]}))
    return vectors


# ---------------------------------------------------------------------------------------------------------- bm_o_vs2 hit counter (vtable 0xB2E500)

C_VT = 0xB2E500
C_CONSTANTS = 0x9347A0
C_STUBS = [
    Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x005770EC, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)),
    Stub(0x005C2F74, args=1), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 16)]),
]


def c_object(*fields):
    """A counter object image (0x380 bytes)."""
    return OBJ, build(0x380, [(0, C_VT), h(0x1C, 0x1234), (0x80, LINK), f(0x38, 1.0), f(0x3C, 2.0), f(0x40, 3.0), h(0x32E, 0x55),
                              (0x344, 3)] + list(fields))


def c_regions(index=5, attacker=(0, 1), entries=None, table_pointer=TABLE):
    """The attacker, the link target, the state table and its global, and the result constants."""
    group, state = attacker
    regions = [(ATT, build(0x340, [h(0x1C, group), h(0x32C, state)])), (LINK, build(0x10, [h(4, index)])),
               (0xAB02BC, dword(table_pointer)), (TABLE, entries or build(0xBA0 * 4 + 8, [], 0x31)),
               (C_CONSTANTS, struct.pack("<8f", 9.0, 8.0, 3.25, -2.5, 7.75, 100.0, 6.0, 5.0))]
    return regions


def c_run(entry, size, obj, regions=None, stack=(), returns=None, st0=False):
    """One counter vector."""
    return go(entry, size, [obj] + (regions if regions is not None else c_regions()), C_STUBS, returns or {}, stack=stack, st0=st0)


def c_vectors():
    """The counter destructors, the constant answers and the hit step."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(c_run(0x0063F384, 33, c_object(), stack=[flags]))
    vectors.append(c_run(0x0063F3A8, 123, (OBJ, build(0x380, [(0, 0xDEADBEEF)]))))
    vectors.append(c_run(0x0063F424, 8, c_object(), stack=[1, 2]))
    # The hit step, through its four entries.
    for entry, size, stack in ((0x0063F440, 501, [ATT]), (0x0063F42C, 20, [ATT, 0x1111]), (0x0063F638, 20, [ATT, 1, 2, 3, 4, 5]), (0x0063F64C, 20, [ATT, 0x2222])):
        for group, state in ((0, 1), (3, 1), (4, 1), (0xFFFF, 1), (0x8000, 1), (1, 0), (1, 2), (1, 0xFFFF), (2, 0x8001)):
            if entry != 0x0063F440 and (group, state) not in ((0, 1), (4, 1), (1, 0)):
                continue
            vectors.append(c_run(entry, size, c_object(), regions=c_regions(attacker=(group, state)), stack=stack, st0=True))
        for counter in (3, 2, 1, 0, 0xFFFFFFFF, 0x80000000, 0x80000001, 0x7FFFFFFF, 0x10001, 0x20003):
            if entry != 0x0063F440 and counter not in (3, 1):
                continue
            vectors.append(c_run(entry, size, c_object((0x344, counter)), stack=stack, st0=True))
    for index in (0, 5, 0xB9F, 0xBA0, 0xFFFF, 0x8000, 0x7FFF, 0xFFFE):
        for counter in (3, 1, 0):
            vectors.append(c_run(0x0063F440, 501, c_object((0x344, counter)), regions=c_regions(index=index), stack=[ATT], st0=True))
    for state in (0, 1, 0x7FFF, 0xFFFF, 0x8000, 0x1234):
        for counter in (3, 1):
            vectors.append(c_run(0x0063F440, 501, c_object((0x344, counter), h(0x32E, state), h(0x1C, 0xABCD)), stack=[ATT], st0=True))
    for counter in (3, 1):
        vectors.append(c_run(0x0063F440, 501, c_object((0x344, counter), (0x80, 0)), stack=[ATT], st0=True))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("0063EBBC_seabed_turigane.json", t_vectors())
    write("0063F01C_bm_o_vs2_signs.json", s_vectors())
    write("0063F384_bm_o_vs2_counter.json", c_vectors())
