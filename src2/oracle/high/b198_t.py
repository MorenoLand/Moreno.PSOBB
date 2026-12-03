"""Batch 198t: 0x0062DFCC..0x006301E8, the player attendant follower (vtables 0xB2A440, 0xB2A5C0) and its link objects (0xB2A740, 0xB2A76C)."""

import json
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from unicorn.x86_const import UC_X86_REG_EAX, UC_X86_REG_ST0  # noqa: E402
from vectors import execute, extension_read, read_extended, write  # noqa: E402
from vectors_low import (FS_BASE, FS_SENTINEL, LOG, LOG_ENTRY, LOG_SIZE, STUB_PAGE, STUBS, Stub, dword,  # noqa: E402
                         fill, scenario)

OBJ = 0x40200000
VT = 0x40300000
LINK = 0x40A00000
LINK_B = 0x40A10000
TARGET = 0x40500000
OTHERS = [0x40510000 + 0x10000 * k for k in range(10)]
PLAYERS = [0x40600000 + 0x10000 * k for k in range(4)]
EFFECT = 0x40700000
TABLE = 0x40800000
RECORD = 0x40810000
BUFFER = 0x40820000
ARCHIVE = 0x40830000
COMMAND = 0x40840000
FPCW = {"fpcw": 0x027F}
SLOT = 0x40E00000

CLS = {"base": 0x11110001, "follower": 0x11110002, "link": 0x11110003, "tracked": 0x11110004,
       "p0": 0x22220000, "p1": 0x22220001, "p2": 0x22220002, "p3": 0x22220003}

SLOT_OFFSETS = (0x24, 0x38, 0x58, 0x5C, 0x60, 0x68, 0xC8, 0x130, 0x144, 0x148, 0x14C, 0x150, 0x154, 0x160)


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x00):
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


def slot_ident(offset):
    """The synthetic address the shared vtable holds for a slot."""
    return SLOT + offset * 0x10


def vtable():
    """The vtable every entity of the vectors points at."""
    return VT, build(0x180, [(offset, slot_ident(offset)) for offset in SLOT_OFFSETS])


def catalog(rets):
    """Every callee of the attendant functions, with the results the vector replays."""
    def r(ident):
        return rets.get(ident, 0)

    def virtual(offset, **kw):
        return Stub(slot_ident(offset), ret=r(slot_ident(offset)), **kw)

    return [
        virtual(0x24, args=2, regs=("ecx",), pop=8), virtual(0x38, regs=("ecx",)),
        virtual(0x58, args=1, regs=("ecx",), pop=4), virtual(0x5C, args=2, regs=("ecx",), pop=8, st0=True),
        virtual(0x60, args=6, regs=("ecx",), pop=0x18, st0=True), virtual(0x68, args=2, regs=("ecx",), pop=8),
        virtual(0xC8, args=1, regs=("ecx",), pop=4), virtual(0x130, args=1, regs=("ecx",), pop=4),
        virtual(0x144, regs=("ecx",)), virtual(0x148, regs=("ecx",)), virtual(0x14C, regs=("ecx",)),
        virtual(0x150, regs=("ecx",)), virtual(0x154, regs=("ecx",)), virtual(0x160, regs=("ecx",)),
        Stub(0x00807E78, ret=r(0x00807E78)), Stub(0x00814298, args=4, deref=[(1, 12)]),
        Stub(0x0050B510, args=2, deref=[(0, 12)], ret=r(0x0050B510)), Stub(0x0082D7B0),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x0082DA80), Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0082D710, args=1),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x00831758, regs=("ecx",)),
        Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=r(0x0082DCBC)), Stub(0x004F7C84, ret=r(0x004F7C84)),
        Stub(0x004D30CC, args=1, ret=r(0x004D30CC)), Stub(0x007B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)]),
        Stub(0x007B52C4, args=2, regs=("ecx",), pop=8), Stub(0x007B52EC, args=2, regs=("ecx",), pop=8),
        Stub(0x007B999C, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x007B9A88, args=2, regs=("ecx",), pop=8),
        Stub(0x007B4E84, args=1), Stub(0x007B4F54, regs=("ecx",)), Stub(0x0077A1F4, regs=("ecx",)),
        Stub(0x007B7E9C, regs=("ecx",)), Stub(0x007B51C4), Stub(0x007B6894, regs=("ecx",)),
        Stub(0x007B798C, regs=("ecx",)), Stub(0x006EA71C, args=1, ret=r(0x006EA71C)),
        Stub(0x0068D5A8, args=1, ret=r(0x0068D5A8)), Stub(0x006946A8, args=2), Stub(0x006945FC, args=2),
        Stub(0x007A9180, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=r(0x007A9180)),
        Stub(0x007BA980, regs=("ecx",), ret=r(0x007BA980)), Stub(0x00687C48, ret=r(0x00687C48)),
        Stub(0x00770738, regs=("ecx",), ret=r(0x00770738)), Stub(0x007706B0, args=1, regs=("ecx",), pop=4),
        Stub(0x007714CC, args=2, regs=("ecx",), pop=8, ret=r(0x007714CC)),
        Stub(0x0077327C, args=1, regs=("ecx",), pop=4), Stub(0x00770748, args=1, regs=("ecx",), pop=4),
        Stub(0x00770660, regs=("ecx",)), Stub(0x007BA278, args=1, regs=("ecx",), pop=4),
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA33C, args=1, regs=("ecx",), pop=4),
        Stub(0x00792FE8, args=2, ret=r(0x00792FE8)), Stub(0x008113BC, args=1), Stub(0x008172AC, regs=("ecx",)),
        Stub(0x006A8EB0, regs=("ecx",), ret=r(0x006A8EB0)), Stub(0x00807AC0, ret=r(0x00807AC0)),
        Stub(0x00807D60, ret=r(0x00807D60)), Stub(0x00807DB8, ret=r(0x00807DB8)),
        Stub(0x005B8610, args=1, regs=("ecx",), pop=4, ret=r(0x005B8610)),
        Stub(0x005B8624, args=1, regs=("ecx",), pop=4, ret=r(0x005B8624)), Stub(0x008581C5, args=1, ret=r(0x008581C5)),
        Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14), Stub(0x004066A8, args=1, regs=("ecx",), pop=4),
        Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 8)]), Stub(0x006936B4, regs=("ecx",), ret=r(0x006936B4)),
        Stub(0x00816D30), Stub(0x00816CB8, args=1), Stub(0x00718300, args=2),
        Stub(0x0082DEF4, regs=("ecx",), deref=[("ecx", 12)], st0=True, ret=r(0x0082DEF4)),
        Stub(0x0082DF08, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x005CABA4, args=1, ret=r(0x005CABA4)),
    ]


def run(read, entry, size, regions, ecx=0, stack=(), rets=None, st0=False, **extra):
    """Run one function with every attendant callee stubbed; st0 also records the float it returns."""
    rets = {} if rets is None else {k: ([v] if isinstance(v, int) else list(v)) for k, v in rets.items()}
    regions = list(regions) + [vtable()]
    stubs = catalog({k: v for k, v in rets.items()})
    extra["rets"] = {f"{k:08x}": [x & 0xFFFFFFFF for x in v] for k, v in rets.items()}
    if not st0:
        return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=FPCW, **extra)
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))]
    by_ident = {}
    for index, stub in enumerate(stubs):
        page = STUBS + STUB_PAGE * index
        memory.append((page, stub.code(page)))
        memory.append((stub.ident, b"\xe9" + struct.pack("<i", page - (stub.ident + 5))))
        by_ident[stub.ident & 0xFFFFFFFF] = stub
    values = dict(FPCW)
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


# ---------------------------------------------------------------- the memory scenes

def instance(fields=(), kind="base", size=0x400):
    """An attendant image: vtable, class id and the fields given."""
    base = [(0x00, VT), (0x04, CLS[kind]), (0x1C, ("h", 0x4000)), (0xA4, LINK), (0x38, ("f", 1.5)), (0x3C, ("f", 2.5)),
            (0x40, ("f", 3.5)), (0x54, ("f", 4.0)), (0x33C, ("f", 10.0)), (0x340, ("f", 20.0)), (0x344, ("f", 30.0)),
            (0x354, ("f", 50.0)), (0x358, ("f", 60.0))]
    return OBJ, build(size, base + list(fields))


def entity(base, fields=(), size=0x400, kind=None):
    """Another entity image (vtable set, class id 0 unless given)."""
    head = [(0x00, VT)]
    if kind:
        head.append((0x04, CLS[kind]))
    return base, build(size, head + list(fields))


def link_object(base=LINK, fields=(), size=0xC0, next_link=0):
    """A link object image: next pointer at +0x10, state at +0xA4 and the owner id word at +0xA8."""
    return base, build(size, [(0x10, next_link)] + list(fields))


def globals_(area=5, enabled=1, party=1, mode=0, scan=1, owner_strike=0, display=0, archive=0, task_list=0x40D00000,
             flags=0x1000, limit=2.0, reach=3.5, scales=None, sound=(0x1001, 0x1002, 0x1003, 0x1004)):
    """The runtime globals the attendant functions read."""
    scales = list(range(1, 17)) if scales is None else scales
    return [
        (0x009C6040, build(0x80, [(0x18, CLS["base"]), (0x1C, CLS["follower"]), (0x20, CLS["link"]), (0x24, CLS["tracked"]),
                                  (0x54, scan), (0x58, CLS["p0"]), (0x5C, CLS["p1"]), (0x60, CLS["p2"]), (0x64, CLS["p3"])])),
        (0x009F9860, dword(enabled)), (0x00AAFCA0, dword(area)), (0x00A9CD68, dword(mode)), (0x00A942C0, dword(party)),
        (0x00A9C4F4, dword(display)), (0x00A48A38, dword(display)), (0x00ACA350, dword(task_list)),
        (0x00A8EEC0, build(0xE0, [(4 * k, ("f", float(scales[k]))) for k in range(len(scales))] + [
            (0xBC, ("f", limit)), (0xD0, ("f", reach)), (0xD4, owner_strike), (0xD8, archive)])),
        (0x00AF0340, build(0x20, [(0x0C, flags)])), (0x00AAB510, build(0x20, [(0x08, 0x5A5A5A5A)])),
        (0x00932AA0, b"".join(dword(v) for v in sound) + bytes(0x10)),
    ]


def scene(entities=(), hits=(), start=0, count=None, end=None):
    """The entity table (index -> pointer or 0), the hit buffer and the counters at 0x00AAE164."""
    table = [0] * 48
    for index, pointer in enumerate(entities):
        table[index] = pointer
    size = len(entities)
    count = size if count is None else count
    end = size if end is None else end
    buffer = list(hits) + [0] * (16 - len(hits))
    return [(0x00AAD6E0, struct.pack("<16I", *buffer) + struct.pack("<48I", *table)),
            (0x00AAE160, struct.pack("<4I", 0, start, count, end) + bytes(0x10))]


def states(index=2, pair=(0x1111, 0x2222), record_fields=()):
    """The spawn record, the state table pointer (0x00AB02BC) and the pair the record indexes."""
    base = TABLE + 0x1000 - 4 * index if index >= 0 else TABLE
    pair_at = base + 4 * index
    regions = [(RECORD, build(0x40, [(0x04, ("h", index))] + list(record_fields))),
               (0x00AB02BC, dword(base))]
    if 0 <= index <= 0xB9F:
        regions.append((pair_at, struct.pack("<HH", *pair) + bytes(0x10)))
    return regions


def stateful(index=2, pair=(0x1111, 0x2222)):
    """The scene a spawn record in range needs, with the record pointer value for the +0x80 field."""
    return states(index, pair), RECORD


# ---------------------------------------------------------------- the base attendant (vtable 0xB2A440)

def base_vectors(read):
    """The functions of 0x0062DFCC..0x0062EE7C that belong to the base attendant."""
    vectors = []
    g = globals_()

    def go(entry, size, regions, ecx=OBJ, stack=(), **kw):
        vectors.append(run(read, entry, size, list(regions) + g, ecx=ecx, stack=stack, **kw))

    def fgo(entry, size, regions, ecx=OBJ, stack=(), **kw):
        vectors.append(run(read, entry, size, list(regions) + g, ecx=ecx, stack=stack, st0=True, **kw))

    # 0x0062DFCC: the ambient sound by sound index.
    for index in (0, 3, 2):
        go(0x0062DFCC, 33, [instance()], rets={0x00807E78: index})
    # 0x0062DFF0: the puff effect (record or none).
    go(0x0062DFF0, 36, [instance()], rets={0x0050B510: 0})
    go(0x0062DFF0, 36, [instance(), (EFFECT, build(0x80, [], 0x33))], rets={0x0050B510: EFFECT})
    # 0x0062E014: the draw routine.
    for state, view in ((3, 1), (3, 0), (2, 1), (0, 0), (-1, 1), (3, 2)):
        go(0x0062E014, 147, [instance([(0x32E, ("h", state)), (0x24, 0x40C00000), (0x34, 0x40C10000), (0x378, 0x1234),
                                        (0x37C, 0x40C20000), (0x380, 0x40C30000)])], rets={slot_ident(0x24): view})
    # 0x0062E0A8 / 0x0062E0C0: the body and the glow draw.
    go(0x0062E0A8, 21, [instance([(0x24, 0x40C00000), (0x34, 0x40C10000)])])
    go(0x0062E0C0, 27, [instance([(0x37C, 0x40C20000), (0x380, 0x40C30000)])])

    # 0x0062E3E0: the placement at the target.
    go(0x0062E3E0, 35, [instance()])

    # 0x0062E404: the hover step (rise, settle, bob).
    for flags, height, ceiling, sine in ((0, 10.0, 4.0, 0.0), (0, 10.0, -10.0, 0.0), (0, 40.0, 4.0, 0.0), (0, 28.0, 4.0, 0.0),
                                         (0, 29.0, 4.0, 0.0), (2, 10.0, 4.0, 0.5), (3, 10.0, 4.0, -0.25), (2, 10.0, 4.0, 0.0)):
        go(0x0062E404, 116, [instance([(0x348, flags), (0x340, ("f", height)), (0x54, ("f", ceiling)), (0x5C, 0x7FFFFF00)])],
           rets={0x0082DCBC: bits(sine)})

    # 0x0062E478: the follow step toward the target.
    target = entity(TARGET, [(0x38, ("f", 100.0)), (0x3C, ("f", 7.0)), (0x40, ("f", -50.0))])
    near = entity(TARGET, [(0x38, ("f", 2.0)), (0x3C, ("f", 7.0)), (0x40, ("f", 4.5))])
    go(0x0062E478, 278, [instance([(0x364, ("h", 0xFFFF))])], rets={0x00770738: TARGET})
    go(0x0062E478, 278, [instance([(0x364, ("h", 3))])], rets={0x00770738: 0})
    go(0x0062E478, 278, [instance([(0x364, ("h", 3))]), target], rets={0x00770738: TARGET, 0x0082DEF4: bits(5000.0)})
    go(0x0062E478, 278, [instance([(0x364, ("h", 3))]), target], rets={0x00770738: TARGET, 0x0082DEF4: bits(1.0)})
    go(0x0062E478, 278, [instance([(0x364, ("h", 3))]), near], rets={0x00770738: TARGET, 0x0082DEF4: bits(2.0)})
    go(0x0062E478, 278, [instance([(0x364, ("h", 3))]), near], rets={0x00770738: TARGET, 0x0082DEF4: bits(1.0)})

    # 0x0062E590: the target acquisition.
    records, record = stateful(2)
    player = entity(PLAYERS[1], [(0x1C, ("h", 1))])
    go(0x0062E590, 67, [instance()], rets={0x007714CC: 0xFFFF})
    go(0x0062E590, 67, [instance([(0x1C, ("h", 0x4000)), (0x80, record)]), player] + records,
       rets={0x007714CC: 1, 0x0068D5A8: PLAYERS[1]})
    go(0x0062E590, 67, [instance([(0x1C, ("h", 3))])], rets={0x007714CC: 0x10002, 0x0068D5A8: 0})

    # 0x0062E5D4: the state record report (low id, no record, bad index, good).
    go(0x0062E5D4, 93, [instance([(0x1C, ("h", 0x3FFF)), (0x80, RECORD)])] + records)
    go(0x0062E5D4, 93, [instance([(0x1C, ("h", 0x4000)), (0x80, 0)])])
    go(0x0062E5D4, 93, [instance([(0x1C, ("h", 0x4000)), (0x80, RECORD)])] + states(-1))
    go(0x0062E5D4, 93, [instance([(0x1C, ("h", 0x4000)), (0x80, RECORD)])] + states(0xBA0))
    go(0x0062E5D4, 93, [instance([(0x1C, ("h", 0x4000)), (0x80, RECORD)])] + states(0xB9F, (7, 9)))
    go(0x0062E5D4, 93, [instance([(0x1C, ("h", 0x4000)), (0x80, RECORD)])] + records)

    # 0x0062E634: the idle entry.
    go(0x0062E634, 63, [instance([(0x30, 0xFFFFFFFF), (0x32E, ("h", 4))])])

    # 0x0062E674 / 0x0062E7F0: the candidate checks (links of the instance's list).
    link = link_object(LINK_B, [(0xA4, 0), (0xA8, ("h", 2))])
    second = link_object(OTHERS[5], [(0xA4, 2), (0xA8, ("h", 1))], next_link=0)
    first = link_object(LINK_B, [(0xA4, 0), (0xA8, ("h", 2))], next_link=OTHERS[5])
    for entry, size in ((0x0062E674, 121), (0x0062E7F0, 121)):
        for kind, candidate_id, cand_state, links, same_target in ((0, 2, 1, [first, second], False), (0, 1, 1, [first, second], False),
                                                                    (0, 2, 2, [], False), (2, 2, 1, [], True), (2, 2, 1, [], False),
                                                                    (0, 9, 1, [], False), (0, 3, 1, [link], False), (0, 3, 0, [], False)):
            cand = entity(OTHERS[0], [(0x1C, ("h", candidate_id)), (0x32C, ("h", cand_state))])
            ref = LINK_B if links else 0
            regions = [instance([(0x34C, kind), (0x18, ref)]), cand] + links
            go(entry, size, regions, stack=[OTHERS[0]],
               rets={0x00770738: OTHERS[0] if same_target else TARGET})
    return vectors


def partner(base, group=7, kind=1, ident=0x4001, cls="p0", record=RECORD, fields=()):
    """A partner attendant the update's alert scan can pick (class, kind, group, id and spawn record)."""
    return entity(base, [(0x04, CLS[cls]), (0x34C, kind), (0x350, group), (0x1C, ("h", ident)), (0x80, record),
                         (0x32E, ("h", 0))] + list(fields))


def update_vectors(read):
    """0x0062E0DC: the base attendant's step."""
    vectors = []
    g = globals_()

    def go(regions, ecx=OBJ, **kw):
        vectors.append(run(read, 0x0062E0DC, 770, list(regions) + g, ecx=ecx, **kw))

    link = link_object(LINK, size=0xC0)
    records, record = stateful(2)
    spare = (RECORD + 0x100, build(0x10, [(0x04, ("h", 0xBA0))]))
    player = entity(PLAYERS[1], [(0x1C, ("h", 1))])

    # paused, then the hover and each state.
    go([instance([(0x32E, ("h", 3))]), link] + scene(), rets={0x004F7C84: 1})
    go([instance([(0x32E, ("h", 3))]), link] + scene(), rets={0x004F7C84: 2})
    for state in (1, 5, -1, 0x100):
        go([instance([(0x32E, ("h", state)), (0x348, 2)]), link] + scene(), rets={0x0082DCBC: bits(0.25)})
    for state in (0, 2):
        go([instance([(0x32E, ("h", state))]), link] + scene(), rets={0x007714CC: 0xFFFF})
        go([instance([(0x32E, ("h", state)), (0x1C, ("h", 0x4000)), (0x80, record)]), link, player] + records + scene(),
           rets={0x007714CC: 1, 0x0068D5A8: PLAYERS[1]})
    # state 3: the countdown, then each kind.
    follow_target = entity(TARGET, [(0x38, ("f", 100.0)), (0x3C, ("f", 7.0)), (0x40, ("f", -50.0))])
    for countdown, kind in ((5, 0), (-1, 0), (0, 0), (5, 2), (-3, 2), (5, 7)):
        go([instance([(0x32E, ("h", 3)), (0x8C, countdown & 0xFFFFFFFF), (0x34C, kind), (0x364, ("h", 4))]), link, follow_target] + scene(),
           rets={0x00770738: TARGET, 0x0082DEF4: bits(2.0)})
    # state 3, kind 1: the alert scan of the entity table.
    scan = [0, OBJ, OTHERS[0], OTHERS[1], OTHERS[2], OTHERS[3], OTHERS[4], OTHERS[5], OTHERS[6], OTHERS[7]]
    others = [partner(OTHERS[0]), entity(OTHERS[1], [(0x04, CLS["follower"]), (0x34C, 1)]),
              partner(OTHERS[2], kind=0), partner(OTHERS[3], group=8), partner(OTHERS[4], ident=0x3FFF),
              partner(OTHERS[5], record=0), partner(OTHERS[6], record=RECORD + 0x100), partner(OTHERS[7], cls="p3")]
    base = [(0x32E, ("h", 3)), (0x34C, 1), (0x350, 7), (0x8C, 4)]
    go([instance(base), link] + others + [spare] + records + scene(scan), ecx=OBJ)
    go([instance(base), link] + others + [spare] + records + scene(scan, start=3), ecx=OBJ)
    go([instance(base + [(0x330, ("h", 1))]), link] + others + [spare] + records + scene(scan))
    go([instance(base), link] + others[:1] + records + scene([OTHERS[0]], start=1, count=1, end=1))
    go([instance(base), link] + records + scene([], start=2, count=0, end=0))
    for cls in ("p1", "p2", "p3"):
        go([instance(base), link, partner(OTHERS[0], cls=cls)] + records + scene([OTHERS[0]]))
    go([instance(base), link, partner(OTHERS[0], cls="p0", ident=0x4000)] + states(0xB9F, (3, 4)) + scene([OTHERS[0]]))
    # state 4: the strike over the hit buffer.
    hits = [OTHERS[0], OTHERS[1], 0, OTHERS[2]]
    live = [1, 1, 0, 1] + [0] * 12
    victims = [entity(OTHERS[k], [(0x1C, ("h", k))]) for k in range(3)]
    for action, parameter in ((0, 0x3F800000), (4, 7), (5, 8), (0x13, 9), (-2 & 0xFFFFFFFF, 1), (0x12, 3)):
        go([instance([(0x32E, ("h", 4)), (0x35C, action), (0x360, parameter), (0x358, ("f", 75.0))]), link] + victims + scene(hits=hits),
           rets={0x006EA71C: live, slot_ident(0x60): [bits(2.5), bits(-1.0), bits(100.0)]})
    return vectors


def reaction_vectors(read):
    """0x0062E6F0, 0x0062E77C, 0x0062E86C, 0x0062E8EC and the small base functions."""
    vectors = []
    g = globals_()

    def go(entry, size, regions, ecx=OBJ, stack=(), st0=False, **kw):
        vectors.append(run(read, entry, size, list(regions) + g, ecx=ecx, stack=stack, st0=st0, **kw))

    owned = link_object(LINK_B, [(0xA4, 0), (0xA8, ("h", 1))], next_link=OTHERS[8])
    settled = link_object(OTHERS[8], [(0xA4, 2), (0xA8, ("h", 2))], next_link=0)
    chain = [owned, settled]
    player = lambda ident, state, extra=(): entity(OTHERS[0], [(0x1C, ("h", ident)), (0x32C, ("h", state))] + list(extra))

    # 0x0062E6F0: the reaction to an action.
    go(0x0062E6F0, 139, [instance()], stack=[0, 0], st0=True)
    for ident, state, action, links in ((9, 1, 0, []), (1, 1, 0, chain), (2, 1, 0, chain), (3, 1, 4, chain), (3, 1, 5, []),
                                         (3, 0, 4, []), (3, 1, 0x13, []), (3, 1, 0x12, []), (3, 1, -1, []), (0, 1, 3, [])):
        go(0x0062E6F0, 139, [instance([(0x18, LINK_B if links else 0)]), player(ident, state)] + links, stack=[OTHERS[0], action & 0xFFFFFFFF],
           st0=True)
    # 0x0062E77C: the reaction to a player.
    for ident, state, strength, links in ((9, 1, 1, []), (1, 1, 1, chain), (2, 1, 1, chain), (3, 1, 0, []), (3, 1, 7, []), (3, 0, 7, []),
                                          (0, 2, 7, [])):
        go(0x0062E77C, 114, [instance([(0x18, LINK_B if links else 0)]), player(ident, state, [(0x116, ("h", strength))])] + links,
           stack=[OTHERS[0]], st0=True)
    # 0x0062E86C: the hit report.
    records, record = stateful(2)
    go(0x0062E86C, 127, [instance([(0x1C, ("h", 0x3FFF)), (0x80, record)])] + records, st0=True)
    go(0x0062E86C, 127, [instance([(0x1C, ("h", 0x4000)), (0x80, 0)])], st0=True)
    go(0x0062E86C, 127, [instance([(0x1C, ("h", 0x4000)), (0x80, record)])] + states(-1), st0=True)
    go(0x0062E86C, 127, [instance([(0x1C, ("h", 0x4000)), (0x80, record)])] + states(0xBA0), st0=True)
    go(0x0062E86C, 127, [instance([(0x1C, ("h", 0x4000)), (0x80, record)])] + records, st0=True)
    go(0x0062E86C, 127, [instance([(0x1C, ("h", 0xFFFF)), (0x80, record)])] + states(0xB9F, (5, 6)), st0=True)
    # 0x0062E8EC: the state record handler.
    for state, flag, spawn in ((5, 1, 1), (5, 0, 1), (5, 1, 0), (3, 0, 1), (3, 1, 0), (4, 1, 1), (0, 0, 1), (-1, 1, 1)):
        command = (COMMAND, build(0x10, [(0x00, ("h", state)), (0x02, ("h", 0x0707))]))
        go(0x0062E8EC, 242, [instance([(0x80, RECORD if spawn else 0), (0x30, 0xFFFFFFFF), (0x08, 0x00020000)]), command] + records,
           stack=[COMMAND, flag])
    go(0x0062E8EC, 242, [instance([(0x80, RECORD), (0x30, 0xFFFFFFFF)]), (COMMAND, build(0x10, [(0x00, ("h", 3)), (0x02, ("h", 0x0707))]))]
       + states(-1), stack=[COMMAND, 0])
    go(0x0062E8EC, 242, [instance([(0x80, RECORD), (0x30, 0xFFFFFFFF)]), (COMMAND, build(0x10, [(0x00, ("h", 5)), (0x02, ("h", 0x0707))]))]
       + states(0xBA0), stack=[COMMAND, 1])
    # 0x0062E9E0: the death effects.
    go(0x0062E9E0, 42, [instance()], rets={0x0050B510: 0})
    # 0x0062EA0C: release of the shared archive.
    go(0x0062EA0C, 30, [], ecx=0)
    vectors.append(run(read, 0x0062EA0C, 30, globals_(archive=ARCHIVE) + [(ARCHIVE, bytes(0x10))]))
    # 0x0062EA2C: the name string.
    go(0x0062EA2C, 13, [], ecx=0, rets={0x00792FE8: 0x40D10000})
    # 0x0062EA3C: the spawn data.
    go(0x0062EA3C, 56, [instance()], stack=[0x40D20000])
    # 0x0062EBF4: the constants initializer.
    vectors.append(scenario(read, 0x0062EBF4, 381, [(0x00A8EEC0, fill(0xE0, 0x5A))]))
    vectors.append(scenario(read, 0x0062EBF4, 381, [(0x00A8EEC0, bytes(0xE0))]))
    # 0x0062ED74 / 0x0062EE7C / 0x00630128: construction, destruction, link creation.
    go(0x0062ED74, 160, [instance([(0x30, 0xFFFFFFFF), (0x34C, 9), (0x358, 0x1234)], size=0x400)], stack=[0x40D30000])
    go(0x0062ED74, 160, [instance([(0x30, 0)], size=0x400)], stack=[0])
    go(0x0062EE7C, 77, [instance()])
    go(0x00630128, 192, [instance([(0x50, ("f", 8.0)), (0x58, ("f", 9.0))]), (LINK_B, bytes(0xC0))], rets={0x005CABA4: LINK_B})
    go(0x00630128, 192, [instance()], rets={0x005CABA4: 0})
    return vectors


def link_vectors(read):
    """0x0062EA74..0x0062F0A0: the link objects of the attendants."""
    vectors = []

    def go(entry, size, regions, ecx=LINK, stack=(), g=None, **kw):
        vectors.append(run(read, entry, size, list(regions) + (globals_() if g is None else g), ecx=ecx, stack=stack, **kw))

    parent = instance([(0x33C, ("f", 11.0)), (0x340, ("f", 12.0)), (0x344, ("f", 13.0)), (0x24, 0x40C00000), (0x34, 0x40C10000),
                       (0x37C, 0x40C20000), (0x380, 0x40C30000)])

    def link(state=0, owner=2, extra=(), kind=None):
        return LINK, build(0xC0, [(0x00, VT), (0x14, OBJ), (0x38, ("f", 1.0)), (0x3C, ("f", 2.0)), (0x40, ("f", 3.0)),
                                  (0xA4, state), (0xA8, ("h", owner)), (0xAC, ("h", 3))] + list(extra))

    def owner_player(state=1, flags=0x10000, ident=2):
        return entity(PLAYERS[2], [(0x1C, ("h", ident)), (0x32C, ("h", state)), (0x33C, flags), (0x38, ("f", 5.0))])

    # 0x0062EA74: the link's step (follow in state 2, search in state 0).
    go(0x0062EA74, 203, [link(2), parent])
    go(0x0062EA74, 203, [link(1), parent])
    go(0x0062EA74, 203, [link(5), parent])
    far = bits(50000.0)
    for rets, player in (({0x0068D5A8: 0}, None), ({0x0068D5A8: PLAYERS[2], 0x007A9180: bits(100.0)}, owner_player(0)),
                         ({0x0068D5A8: PLAYERS[2], 0x007A9180: bits(100.0)}, owner_player(1, 0x10000)),
                         ({0x0068D5A8: PLAYERS[2], 0x007A9180: bits(100.0)}, owner_player(1, 0)),
                         ({0x0068D5A8: PLAYERS[2], 0x007A9180: bits(40000.0)}, owner_player(1, 0x10000)),
                         ({0x0068D5A8: PLAYERS[2], 0x007A9180: far, 0x007BA980: [4, 4]}, owner_player(1, 0x10000)),
                         ({0x0068D5A8: PLAYERS[2], 0x007A9180: far, 0x007BA980: [4, 5]}, owner_player(1, 0x10000)),
                         ({0x0068D5A8: PLAYERS[2], 0x007A9180: far, 0x007BA980: [0x10004, 4]}, owner_player(1, 0x30000))):
        go(0x0062EA74, 203, [link(0), parent] + ([player] if player else []), rets=rets)
    # 0x0062EB40: the link's draw.
    for shown, state, view in ((2, 2, 1), (2, 2, 0), (2, 0, 1), (3, 2, 1), (2, 3, 1)):
        go(0x0062EB40, 178, [link(state, extra=[(0x60, 0x2222), (0x94, 0)]), parent], rets={0x004D30CC: shown, slot_ident(0x24): view})
    # 0x0062EE14 / 0x0062EECC: the link constructor and destructor.
    go(0x0062EE14, 101, [(LINK, build(0xC0, [(0x00, 0x7777)], 0x66))], stack=[OBJ, 0x12345])
    go(0x0062EE14, 101, [(LINK, build(0xC0, [(0x00, 0x7777)], 0x66))], stack=[0, 0xFFFF])
    go(0x0062EECC, 77, [link(2)])
    # 0x0062EF1C: the tracked link's step.
    players = [PLAYERS[0], PLAYERS[1], 0, PLAYERS[3]]

    def seats(*specs):
        return [entity(PLAYERS[k], [(0x1C, ("h", ident)), (0x32C, ("h", state)), (0x33C, flags), (0x38, ("f", 5.0))])
                for k, (ident, state, flags) in enumerate(specs)]

    for state in (2, 4):
        go(0x0062EF1C, 307, [link(state, extra=[(0x00, VT)]), parent])
    sweep = [(2, 1, 0x10000), (0, 1, 0x10000), (0, 1, 0), (3, 1, 0)]
    for scan, mode in ((0, 0), (1, 0), (1, 1)):
        go(0x0062EF1C, 307, [link(0), parent] + seats(*sweep), g=globals_(scan=scan), rets={0x0068D5A8: players, 0x00687C48: mode,
                                                                                              0x007A9180: [bits(1.0)] * 4})
    go(0x0062EF1C, 307, [link(0), parent] + seats((2, 0, 0x10000), (0, 2, 0x10000), (2, 1, 0x10000), (0, 1, 0)),
       rets={0x0068D5A8: players, 0x00687C48: 1, 0x007A9180: [bits(1.0)] * 4})
    go(0x0062EF1C, 307, [link(0), parent] + seats((9, 1, 0x10000), (9, 1, 0x10000), (9, 1, 0x10000), (9, 1, 0x10000)),
       rets={0x0068D5A8: players, 0x00687C48: 1, 0x007A9180: [far, far, far, far], 0x007BA980: [1, 2, 3, 3, 9, 9, 9, 9]})
    go(0x0062EF1C, 307, [link(0), parent] + seats((2, 1, 0), (3, 1, 0), (3, 1, 0), (3, 1, 0)),
       rets={0x0068D5A8: players, 0x00687C48: 1, 0x007A9180: [bits(1.0)] * 4})
    go(0x0062EF1C, 307, [link(0), parent] + seats((2, 1, 0x10000), (3, 1, 0), (3, 1, 0), (3, 1, 0)),
       rets={0x0068D5A8: players, 0x00687C48: 1, 0x007A9180: [bits(1.0)] * 4})
    # 0x0062F050 / 0x0062F0A0: the tracked link's destructor and constructor.
    go(0x0062F050, 77, [link(2)])
    go(0x0062F0A0, 53, [(LINK, build(0xC0, [(0x00, 0x7777)], 0x66))], stack=[OBJ, 0x12345, 0x23456])
    return vectors


def follower(fields=(), size=0x400):
    """A follower attendant image (class id of the follower, owner id 0, group words 2 and 1)."""
    base = [(0x2DC, ("h", 0)), (0x2E, ("h", 2)), (0x28, ("h", 1)), (0x386, ("h", 0x14)), (0x88, 3), (0x84, 0)]
    return instance(base + list(fields), kind="follower", size=size)


def other(k, ident, flags=0, own=2, group=1, cls=None, state=0, fields=()):
    """An entity of the table: the id word, flags, the two group words, the class and the state word."""
    size = 0x900 if ident < 0x1000 else 0x400
    head = [(0x1C, ("h", ident)), (0x30, flags), (0x2E, ("h", own)), (0x28, ("h", group)), (0x32C, ("h", state)),
            (0x3F0, 5), (0x38, ("f", 8.0))]
    return entity(OTHERS[k], head + list(fields), size=size, kind=cls)


def owner_player(fields=()):
    """The owner's player image (area 5)."""
    return entity(PLAYERS[0], [(0x1C, ("h", 0)), (0x3F0, 5), (0x38, ("f", 1.0)), (0x3C, ("f", 2.0)), (0x40, ("f", 3.0)),
                               (0x60, 0x1234), (0x2E, ("h", 3)), (0x28, ("h", 4))] + list(fields), size=0x400)


def follower_update_vectors(read):
    """0x0062F400: the follower's step."""
    vectors = []

    def go(regions, g=None, **kw):
        vectors.append(run(read, 0x0062F400, 994, list(regions) + (globals_() if g is None else g), ecx=OBJ, **kw))

    link = link_object(LINK)
    owner = owner_player()
    # the steady states: 0/2 look for a target, 3 counts down, others do nothing.
    for state in (1, 5, -1, 9):
        go([follower([(0x32E, ("h", state)), (0x348, 2)]), link] + scene(), rets={0x0082DCBC: bits(0.5)})
    for state, count in ((0, 0), (2, 1), (0, 1)):
        close = other(0, 0x1500, own=2, group=1, fields=[(0x38, ("f", 1.0))])
        go([follower([(0x32E, ("h", state)), (0x84, 0)]), link, close] + scene([OTHERS[0]], count=count),
           rets={0x007A9180: bits(10.0)})
    for countdown in (5, 0, -1):
        go([follower([(0x32E, ("h", 3)), (0x88, countdown & 0xFFFFFFFF)]), link] + scene())
    # the strike over the entity table.
    inst = [(0x32E, ("h", 4)), (0x35C, 1), (0x360, 0x3F000000), (0x358, ("f", 60.0))]
    near, far = bits(100.0), bits(5000.0)
    ents = [other(0, 0x4001, cls="follower"), other(1, 0x4002, cls="base"), other(2, 0x1500), other(3, 1, state=1),
            other(4, 2, state=2), other(5, 0)]
    table = [0, OBJ, OTHERS[0], OTHERS[1], OTHERS[2], OTHERS[3], OTHERS[4], OTHERS[5]]
    gets = {0x0068D5A8: PLAYERS[0], 0x00770738: [OTHERS[0], OTHERS[0], OTHERS[2], OTHERS[2], OTHERS[3], OTHERS[3], OTHERS[4]],
            0x006EA71C: 1, 0x00687C48: 1, 0x006936B4: 0x40D40000}
    for action, offer, owner_strike, party, ranges in ((1, 1, 1, 1, [near]), (2, 1, 0, 1, [near, near, near, near]),
                                                        (1, 0, 0, 0, [far, far, far, far]), (2, 0, 1, 1, [near, far, near, far])):
        rets = dict(gets)
        rets.update({slot_ident(0x58): offer, 0x007A9180: ranges})
        go([follower(inst[:1] + [(0x35C, action)] + inst[2:]), link, owner] + ents + scene(table),
           g=globals_(owner_strike=owner_strike, party=party), rets=rets)
    # a missing owner falls back to the follower itself; empty tables end at once.
    go([follower(inst), link] + scene(), rets={0x0068D5A8: 0})
    go([follower(inst), link, owner] + scene([0, 0, 0]), rets={0x0068D5A8: PLAYERS[0]})
    # each filter of the loop, one entity at a time.
    filters = [other(0, 3, flags=0x800), other(0, 3, flags=0x4000000), other(0, 3, own=7, group=9), other(0, 3, own=7, group=1),
               other(0, 3, own=7, group=2), other(0, 0xFFFF), other(0, 0), other(0, 0x1500, own=7, group=9)]
    for entity_image in filters:
        for strike in (0, 1):
            go([follower(inst), link, owner, entity_image] + scene([OTHERS[0]]), g=globals_(owner_strike=strike),
               rets={**gets, 0x007A9180: near, slot_ident(0x58): 1})
    # player details: area mismatch, party, the +0x8FC flag, the state word and the announce latch.
    for party, flag, area, state, announced, ranges in ((1, 0, 5, 1, 0, near), (0, 0, 5, 1, 0, near), (0, 1, 5, 1, 0, near),
                                                         (1, 0, 4, 1, 0, near), (1, 0, 5, 2, 0, near), (1, 0, 5, 1, 1, near),
                                                         (1, 0, 5, 1, 0, far), (1, 0, 5, 2, 1, near), (1, 0, 5, 0, 7, near)):
        victim = other(0, 1, state=state, fields=[(0x8FC, flag), (0x3F0, area)])
        go([follower(inst + [(0x388, announced)]), link, owner, victim] + scene([OTHERS[0]]), g=globals_(party=party),
           rets={**gets, 0x007A9180: ranges, 0x00770738: OTHERS[0]})
    victim = other(0, 1, state=1)
    go([follower(inst[:1] + [(0x35C, 2)] + inst[2:]), link, owner, victim] + scene([OTHERS[0]]), rets={**gets, 0x007A9180: near})
    for cls, ranges in (("follower", near), ("base", near), (None, near), ("follower", far)):
        victim = other(0, 0x4001, cls=cls)
        go([follower(inst), link, owner, victim] + scene([OTHERS[0]]), rets={**gets, 0x007A9180: ranges, 0x00770738: OTHERS[0]})
    for target, offer in ((0, 1), (OTHERS[0], 0), (OTHERS[0], 1)):
        victim = other(0, 0x1500)
        go([follower(inst), link, owner, victim] + scene([OTHERS[0]]),
           rets={**gets, 0x007A9180: near, 0x00770738: target, slot_ident(0x58): offer})
    return vectors


def follower_vectors(read):
    """The follower's small functions: announcements, commands, effects, the archive and the target search."""
    vectors = []

    def go(entry, size, regions, ecx=OBJ, stack=(), g=None, st0=False, **kw):
        vectors.append(run(read, entry, size, list(regions) + (globals_() if g is None else g), ecx=ecx, stack=stack, st0=st0, **kw))

    owner = owner_player()
    # 0x0062F1A0: the announcement.
    for argument, mode, player, name in ((0, 1, PLAYERS[0], 0x40D40000), (OTHERS[0], 0, PLAYERS[0], 0x40D40000),
                                          (OTHERS[0], 1, 0, 0x40D40000), (OTHERS[0], 1, PLAYERS[0], 0),
                                          (OTHERS[0], 2, PLAYERS[0], 0x40D40000)):
        go(0x0062F1A0, 115, [follower([(0x2DC, ("h", 3))]), owner], stack=[argument],
           rets={0x00687C48: mode, 0x0068D5A8: player, 0x006936B4: name})
    # 0x0062F214: the owner's name.
    for player, name in ((PLAYERS[0], 0x40D40000), (0, 0x40D40000), (PLAYERS[0], 0)):
        go(0x0062F214, 34, [follower([(0x2DC, ("h", 2))]), owner], rets={0x0068D5A8: player, 0x006936B4: name})
    # 0x0062F238: the reaction to a hit.
    mate = other(0, 0x4001, cls="follower")
    stranger = other(0, 0x4001, cls="base")
    for state, source, timer in ((-1, mate, 3), (0, mate, 3), (1, mate, 0x40), (2, mate, 0xF), (2, mate, 0x10), (1, stranger, 3),
                                 (0, None, 3), (3, mate, 3), (4, mate, 3), (5, mate, 3), (9, stranger, 3)):
        regions = [follower([(0x32E, ("h", state)), (0x88, timer)])] + ([source] if source else [])
        go(0x0062F238, 108, regions, stack=[OTHERS[0] if source else 0], st0=True)
    # 0x0062F2A4 / 0x0062F2BC: not-the-target checks.
    for entry in (0x0062F2A4, 0x0062F2BC):
        for target in (OTHERS[0], OTHERS[1], 0):
            go(entry, 24, [follower()], stack=[OTHERS[0]], rets={0x00770738: target})

    # 0x0062F2D4: a command to the follower the table holds under the command's tag.
    def with_action(action, tag=0x15):
        return (COMMAND, build(0x10, [(0x04, ("h", tag)), (0x06, ("h", action))]))

    go(0x0062F2D4, 226, [], ecx=0, stack=[0])
    for action in (0, 1, 2, 3):
        for state in (-1, 0, 1, 2, 3, 4):
            found = other(2, 0x4001, cls="follower", state=state, fields=[(0x386, ("h", 0x15))])
            decoys = [other(0, 0x4001, cls="base", fields=[(0x386, ("h", 0x15))]), other(1, 0x4001, cls="follower", fields=[(0x386, ("h", 9))])]
            go(0x0062F2D4, 226, decoys + [found, with_action(action)] + scene([0, OTHERS[0], OTHERS[1], OTHERS[2]], start=1, count=2, end=4),
               ecx=0, stack=[COMMAND])
    go(0x0062F2D4, 226, [with_action(1)] + scene([0, 0, 0], start=1, count=2, end=3), ecx=0, stack=[COMMAND])
    go(0x0062F2D4, 226, [with_action(1)] + scene([0, 0, 0], start=2, count=2, end=3), ecx=0, stack=[COMMAND])
    go(0x0062F2D4, 226, [with_action(1), other(0, 0x4001, cls="follower", fields=[(0x386, ("h", 0x16))])]
       + scene([OTHERS[0]], start=0, count=1, end=1), ecx=0, stack=[COMMAND])
    # 0x0062F3B8: the state command record.
    for argument in (0, 1, 2, 3, 0xFFFF, 0x8000):
        go(0x0062F3B8, 72, [follower([(0x1C, ("h", 0x4123)), (0x386, ("h", 0x33))])], stack=[argument])
    # 0x0062F7E4: release of every follower in the table.
    table = [OTHERS[0], 0, OTHERS[1], OTHERS[2]]
    members = [other(0, 0x4001, cls="follower"), other(1, 0x4001, cls="base"), other(2, 0x4003, cls="follower", fields=[(0x08, 0x00020002)])]
    go(0x0062F7E4, 74, members + scene(table, start=1, count=1, end=4), ecx=0)
    go(0x0062F7E4, 74, members + scene(table, start=0, count=0, end=0), ecx=0)
    go(0x0062F7E4, 74, members + scene(table), ecx=0)
    # 0x0062F950: the destructor.
    go(0x0062F950, 102, [follower()])
    # 0x0062FFD0: the effects by action.
    for action in (0xF, 0x10, 0x12, 0x13, 6, 7, 8, 5, 0, 1, 0xE, 0xFFFFFFFF, 0x80000000):
        go(0x0062FFD0, 132, [follower([(0x35C, action)]), (EFFECT, bytes(0x80))], rets={0x0050B510: EFFECT})
    go(0x0062FFD0, 132, [follower([(0x35C, 1)])], rets={0x0050B510: 0})
    # 0x00630054 / 0x0063007C: the state entries.
    for entry in (0x00630054, 0x0063007C):
        go(entry, 39, [follower([(0x30, 0xFFFFFFFF), (0x32E, ("h", 9))])])
        go(entry, 39, [follower([(0x30, 0x00040000)])])
    # 0x006300A4: loading the archive.
    go(0x006300A4, 131, [(ARCHIVE, bytes(0x20))], ecx=0, rets={0x008581C5: ARCHIVE})
    go(0x006300A4, 131, [], ecx=0, rets={0x008581C5: 0})
    # 0x0062F0D8: the tracked link creator.
    go(0x0062F0D8, 199, [follower([(0x50, ("f", 8.0)), (0x58, ("f", 9.0)), (0x2DC, ("h", 3))]), (LINK_B, bytes(0xC0))], rets={0x005CABA4: LINK_B})
    go(0x0062F0D8, 199, [follower()], rets={0x005CABA4: 0})
    # 0x0062FDF8: the target search.
    gets = {0x007A9180: [bits(100.0), bits(100.0), bits(9000.0), bits(100.0), bits(100.0), bits(100.0)], 0x006A8EB0: 1}
    near_entities = [other(0, 3), other(1, 0x4001), other(2, 0x2000), other(3, 0xFFFF), other(4, 0, flags=0x800),
                     other(5, 0, own=7, group=9), other(6, 2, fields=[(0x3F0, 4)])]
    table = [0, OBJ, OTHERS[0], OTHERS[1], OTHERS[2], OTHERS[3], OTHERS[4], OTHERS[5], OTHERS[6]]
    for delay in (0, 3, -2, 1):
        go(0x0062FDF8, 469, [follower([(0x84, delay & 0xFFFFFFFF), (0x364, ("h", 5))]), link_object(LINK)] + near_entities + scene(table, count=len(table)),
           rets=gets)
    for strike, flag in ((0, 1), (1, 1), (0, 0), (0, 2)):
        go(0x0062FDF8, 469, [follower([(0x2DC, ("h", 3))]), other(0, 3), other(1, 4)] + scene([OTHERS[0], OTHERS[1]]),
           g=globals_(owner_strike=strike), rets={**gets, 0x006A8EB0: flag})
    far = other(0, 5, fields=[(0x38, ("f", 500.0))])
    go(0x0062FDF8, 469, [follower(), far] + scene([OTHERS[0]]), rets={0x007A9180: bits(9000.0)})
    go(0x0062FDF8, 469, [follower(), far] + scene([OTHERS[0]], start=1, count=0, end=1), rets={0x007A9180: bits(10.0)})
    go(0x0062FDF8, 469, [follower()] + scene([]), rets=gets)
    return vectors


def construct_vectors(read):
    """0x0062F830 and 0x0062F9B8: the follower's factory and constructor."""
    vectors = []

    def go(entry, size, regions, ecx=OBJ, stack=(), g=None, **kw):
        vectors.append(run(read, entry, size, list(regions) + (globals_() if g is None else g), ecx=ecx, stack=stack, **kw))

    owner = other(0, 0, own=3, group=6, fields=[(0x38, ("f", 11.0)), (0x3C, ("f", 12.0)), (0x40, ("f", 13.0)), (0x60, 0x4321)])
    player = owner_player([(0x3F0, 5)])
    models = {0x005B8610: [0x40E10000, 0x40E10010, 0x40E10020, 0x40E10030], 0x005B8624: [0x40E20000, 0x40E20010, 0x40E20020, 0x40E20030]}

    def ok(extra=None):
        rets = {0x0068D5A8: PLAYERS[0], 0x00807AC0: 5, 0x00807D60: 1, 0x00807DB8: 0, 0x006A8EB0: [1, 0, 1], 0x005CABA4: [OBJ, LINK_B]}
        rets.update(models)
        rets.update(extra or {})
        return rets

    # 0x0062F9B8: the constructor, by kind and by guard.
    link = (LINK_B, bytes(0xC0))
    fresh = (OBJ, build(0x400, [], 0x00))
    for kind in (0, 1, 2, 3, 4, -1, 99):
        go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], kind & 0xFFFFFFFF, 7], rets=ok())
    for variant in (0, 0x14, 0xFFFF):
        go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 2, variant], rets=ok())
    # kind 0's reach: the mode flag (1: the global reach, else the scaled count), the floor at zero.
    for flag, area, count, scale in ((1, 5, 2, 3.0), (0, 5, 2, 3.0), (0, 3, 0, 1.0), (0, 5, -400, 2.0), (0, 5, 40, -2.0), (2, 5, 1, 1.0)):
        go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 0, 1],
           g=globals_(scales=[scale] * 16), rets=ok({0x006A8EB0: [flag, 1], 0x00807AC0: area, slot_ident(0x38): count}))
    # the limited mode of the area global.
    for mode, flag in ((3, 0), (3, 1), (3, 2), (2, 0), (0, 0)):
        go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], g=globals_(mode=mode), rets=ok({0x006A8EB0: [flag]}))
    # guards that leave the object released.
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[0, 1, 3], rets=ok())
    go(0x0062F9B8, 1088, [fresh, other(0, 0x1000), player, link], stack=[OTHERS[0], 1, 3], rets=ok())
    go(0x0062F9B8, 1088, [fresh, other(0, 0xFFFF), player, link], stack=[OTHERS[0], 1, 3], rets=ok())
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], rets=ok({0x0068D5A8: 0}))
    go(0x0062F9B8, 1088, [fresh, owner, entity(PLAYERS[0], [(0x3F0, 6)]), link], stack=[OTHERS[0], 1, 3], rets=ok())
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], g=globals_(enabled=0), rets=ok())
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], rets=ok({0x00807D60: 0}))
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], rets=ok({0x00807D60: 2}))
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], rets=ok({0x00807DB8: 1}))
    go(0x0062F9B8, 1088, [fresh, owner, player, link], stack=[OTHERS[0], 1, 3], rets=ok({0x005CABA4: [OBJ, 0]}))

    # 0x0062F830: the factory and its guards.
    def make(kind=1, variant=3, g=None, regions=None, extra=None):
        go(0x0062F830, 287, regions or [fresh, owner, player, link], ecx=0, stack=[OTHERS[0], kind & 0xFFFF, variant & 0xFFFF], g=g,
           rets=ok(extra))

    make()
    make(kind=0, variant=0)
    make(kind=3, variant=0x14)
    make(kind=4)
    make(kind=-1)
    make(variant=0x15)
    make(variant=-1)
    make(g=globals_(enabled=0))
    make(extra={0x0068D5A8: 0})
    make(extra={0x00807DB8: 1})
    make(extra={0x00807D60: 0})
    make(extra={0x005CABA4: [0, 0]})
    make(regions=[fresh, other(0, 0xFFFF), player, link])
    make(regions=[fresh, other(0, 0x1000), player, link])
    make(regions=[fresh, owner, entity(PLAYERS[0], [(0x3F0, 9)]), link])
    go(0x0062F830, 287, [fresh, owner, player, link], ecx=0, stack=[0, 1, 3], rets=ok())
    return vectors


def write_parts(subject, vectors, limit=800000):
    """Write the vectors as fixtures under about limit bytes each, named by the lowest entry of each part."""
    parts, current, size = [], [], 0
    for vector in vectors:
        weight = len(json.dumps(vector)) + 16
        if current and size + weight > limit:
            parts.append(current)
            current, size = [], 0
        current.append(vector)
        size += weight
    parts.append(current)
    for index, part in enumerate(parts):
        suffix = "" if index == 0 else f"_{index + 1}"
        write(f"{min(v['entry'] for v in part):08X}_{subject}{suffix}.json", part)


def generate(read):
    """Write the batch's fixtures."""
    write_parts("attendant_base", base_vectors(read))
    write_parts("attendant_update", update_vectors(read))
    write_parts("attendant_reactions", reaction_vectors(read))
    write_parts("attendant_links", link_vectors(read))
    write_parts("attendant_follower", follower_vectors(read))
    write_parts("attendant_follower_update", follower_update_vectors(read))
    write_parts("attendant_follower_construct", construct_vectors(read))
