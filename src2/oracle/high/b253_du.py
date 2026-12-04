"""Batch 253, tag du: 0x00691C54..0x006928E4, the player roster code (the 12-slot player table at 0x00A94254).

The fixtures cover the stat material uses, the per-player helpers, the flag task factory (vtable 0x00B39444), the player
table walks and the revival handler with its scape doll and subcommand helpers.
Every callee outside the range is a logging stub; 0x0068D5AC (id in eax) logs eax in the edx field and 0x0069320E logs eax,
ecx and edx. Each vector lists every stub's return values as "rXXXXXXXX" and the dwords a stub stores as "sXXXXXXXX".
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import LOG_COUNT, LOG_ENTRIES, LOG_SHIFT, Stub, dword, fill, scenario  # noqa: E402

PLAYER = 0x40200000
PLAYER_STEP = 0x1000
STATS = 0x40300000
SAVE = 0x40310000
QUERY = 0x40320000
VTABLE = 0x40330000
RECORD = 0x40340000
OWNED = 0x40350000
CREATED = 0x40360000
TASK = 0x40370000
CALLBACK = 0x40F00000
VIRTUAL30 = 0x40F00040
VIRTUAL108 = 0x40F00080

TABLE = 0x00A94254
MASK_GLOBAL = 0x00A9C4EC
LOCAL_ID_GLOBAL = 0x00A9C4F4
LOBBY_GATE = 0x00AAB1CC
ONLINE_GATE = 0x00A95624
HELD_GLOBAL = 0x00AC9D58
TASK_PARENT_GLOBAL = 0x00ACA344
NULL_PAGE = 0

SIZES = {
    0x691C54: 67, 0x691C98: 43, 0x691CC4: 67, 0x691D08: 43, 0x691D34: 67, 0x691D78: 43, 0x691DA4: 41, 0x691DD0: 41,
    0x691DFC: 18, 0x691E10: 28, 0x691E2C: 39, 0x691E54: 42, 0x691E80: 75, 0x691ECC: 143, 0x691F5C: 20, 0x691F70: 161,
    0x692014: 53, 0x69204C: 27, 0x692068: 33, 0x69208C: 29, 0x6920AC: 748, 0x692398: 65, 0x6923DC: 175, 0x69248C: 130,
    0x692510: 200, 0x6925D8: 147, 0x69266C: 80, 0x6926BC: 19, 0x6926D0: 11, 0x6926DC: 11, 0x6926E8: 11, 0x6926F4: 39,
    0x69271C: 43, 0x692748: 65, 0x69278C: 119, 0x692804: 21, 0x69281C: 65, 0x692860: 72, 0x6928A8: 22, 0x6928C0: 33,
}


class EaxStub(Stub):
    """A stub for a callee that takes its argument in eax: it logs eax in the edx field of the entry."""

    def code(self, page):
        """Return the stub body with a mov edx, eax in front (the return table stays at +0x380)."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        return (b"\x89\xc2" + head).ljust(0x380, b"\xcc") + body[0x380:]


class RegisterTripleStub(Stub):
    """0x0069320E: logs eax, ecx and edx (its three register arguments) and returns."""

    def code(self, page):
        """Return a body that stores the ident, ecx, edx and eax in the next log entry."""
        body = b"\x56" + b"\x8b\x35" + dword(LOG_COUNT) + b"\xc1\xe6" + bytes([LOG_SHIFT]) + b"\x81\xc6" + dword(LOG_ENTRIES)
        body += b"\xc7\x06" + dword(self.ident) + b"\x89\x4e\x04\x89\x56\x08\x89\x46\x0c"
        body += b"\xff\x05" + dword(LOG_COUNT) + b"\x5e\xc3"
        return body.ljust(0x400, b"\xcc")

    def line(self, entry, frame=None):
        """Format the entry as ident, eax, ecx, edx."""
        ident, ecx, edx, eax = struct.unpack_from("<4I", entry, 0)
        return f"{ident:08x} eax={eax:08x} ecx={ecx:08x} edx={edx:08x}"


class ItemQueryClearStub(Stub):
    """0x005D6A3C: logs ecx and clears the 0x14-byte item query at ecx the way the original does (+0xC = -1, the rest 0)."""

    def code(self, page):
        """Return the clearing stores followed by the logging body."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        clear = b"\xc7\x41\x0c\xff\xff\xff\xff" + b"\xc7\x01" + dword(0) + b"\xc7\x41\x04" + dword(0)
        clear += b"\xc7\x41\x08" + dword(0) + b"\xc7\x41\x10" + dword(0)
        return (clear + head).ljust(0x380, b"\xcc") + body[0x380:]


TC = ("ecx",)


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int) or ("b", int)."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def fitted(fields):
    """The smallest 0x40-multiple size that holds every field (the code reads no other player bytes)."""
    return max([0x40] + [(offset + 4 + 0x3F) & ~0x3F for offset, _ in fields])


def player(fields=(), seed=0x5A, index=0):
    """A player object region sized to its fields (index selects one of the player blocks)."""
    return PLAYER + PLAYER_STEP * index, build(fitted(fields), fields, seed)


def null_page(fields):
    """The page at address 0, which the original reads through a null player pointer."""
    return NULL_PAGE, build(fitted(fields), fields, 0x00)


def table(entries):
    """The 12-slot player table region; entries is a list of 12 dwords."""
    return TABLE, b"".join(dword(e) for e in entries)


def globals_regions(mask=0x0000FFFF, local_id=3, lobby_gate=0, online_gate=0, held=0x00C0FFEE, task_parent=0x40500000):
    """The single-dword globals the roster code reads."""
    return [(MASK_GLOBAL, dword(mask) + dword(0x77777777) + dword(local_id)), (LOBBY_GATE, dword(lobby_gate)),
            (ONLINE_GATE, dword(online_gate)), (HELD_GLOBAL, dword(held)), (TASK_PARENT_GLOBAL, dword(task_parent))]


def vtable_region():
    """The player vtable with its +0x30 and +0x108 slots pointing at stubs."""
    return VTABLE, build(0x200, [(0x30, VIRTUAL30), (0x108, VIRTUAL108)], 0x00)


IMAGE = {}


def run(entry, regions, stubs, ecx=0, stack=()):
    """One scenario; each stub's return list and stored dwords are kept for the replay."""
    extra = {}
    for stub in stubs:
        extra["r%08X" % stub.ident] = [v & 0xFFFFFFFF for v in (stub.ret + [stub.ret[-1]] * 16)[:16]]
        if stub.stores:
            extra["s%08X" % stub.ident] = [[a, v & 0xFFFFFFFF] for a, v in stub.stores]
    return scenario(IMAGE["read"], entry, SIZES[entry], regions, list(stubs), ecx=ecx, stack=list(stack), **extra)


# Fixture 1: the stat material uses (0x00691C54..0x00691DFC).

def material_vectors():
    """The evade, defense and luck material uses, their clamped stat adds, and the +0x2C0 / +0x2C2 material uses."""
    vectors = []
    uses = ((0x691C54, 4), (0x691CC4, 8), (0x691D34, 0xC))
    adds = {0x691C54: 0x691C98, 0x691CC4: 0x691D08, 0x691D34: 0x691D78}

    def stat_regions(cls=2, caps=None, stats_pointer=0x40400000):
        caps = caps or {4: 0x0064, 8: 0x00C8, 0xC: 0x012C}
        return [player([(0x2B4, stats_pointer), b(0x961, cls)]), (STATS, build(0x20, [h(o, v) for o, v in caps.items()], 0x33))]

    for entry, _ in uses:
        for lobby in (0, 1):
            for amount in (0, 1, 7, 51, 52, 255, 0x12345633):
                stubs = [Stub(0x688B8C, ret=lobby), Stub(0x6AC458, args=1, ret=STATS), RegisterTripleStub(0x69320E),
                         Stub(0x6A6EF4, regs=TC, args=3, pop=0xC, ret=amount & 1)]
                vectors.append(run(entry, stat_regions(), stubs, ecx=PLAYER, stack=[amount]))
        for cls in (0x80, 0xFF, 9):
            stubs = [Stub(0x688B8C, ret=0x10), Stub(0x6AC458, args=1, ret=STATS), RegisterTripleStub(0x69320E),
                     Stub(0x6A6EF4, regs=TC, args=3, pop=0xC, ret=0xFFFFFFFF)]
            vectors.append(run(entry, stat_regions(cls, {4: 0x8000, 8: 0xFFFF, 0xC: 0x7FFF}, 0xFFFFFFFE), stubs, ecx=PLAYER, stack=[40]))
        add = adds[entry]
        for amount, caps, pointer in ((0, None, 0x40400000), (5, {4: 0x8000, 8: 0x8001, 0xC: 0xFFFF}, 0x40400010),
                                       (0x7FFF, None, 0xFFFFFFFC), (0x8000, {4: 1, 8: 2, 0xC: 3}, 0), (0xFFFF, None, 0x12345678),
                                       (0x12348001, None, 0x40400000)):
            stubs = [Stub(0x6AC458, args=1, ret=STATS), RegisterTripleStub(0x69320E)]
            vectors.append(run(add, stat_regions(caps=caps, stats_pointer=pointer), stubs, ecx=PLAYER, stack=[amount]))
    for entry, callee in ((0x691DA4, 0x770BA4), (0x691DD0, 0x770C18)):
        for lobby in (0, 1, 0x100):
            for amount in (0, 3, 51, 52, 200, 0xFFFFFF01):
                stubs = [Stub(0x688B8C, ret=lobby), Stub(callee, regs=TC, args=1, pop=4, ret=0x1000 + amount)]
                vectors.append(run(entry, [player()], stubs, ecx=PLAYER, stack=[amount]))
    write("00691C54_player_roster_materials.json", vectors)
    return len(vectors)


# Fixture 2: the per-player helpers.

def member_vectors():
    """0x00691DFC..0x006928BC: the per-player field helpers."""
    vectors = []
    for pid, value in ((0, 0x12345678), (5, 0), (0xFFFF, 0xFFFFFFFF)):
        regions = [player([h(0x1C, pid)]), (SAVE, build(0x220, [(0x218, value)], 0x44))]
        vectors.append(run(0x691DFC, regions, [Stub(0x6C1BD4, args=1, ret=SAVE)], ecx=PLAYER))
    for kind in (1, 0, 2, 0xFFFF, 0x0101):
        vectors.append(run(0x691E10, [player([h(0x32C, kind), (0x634, 0xABCDEF01)])], [Stub(0x77D578, regs=TC)], ecx=PLAYER))
    for kind, pid, value in ((1, 4, 7), (1, 0xFFFF, 0x8000), (1, 0x8001, 0xFFFF), (0, 4, 7), (2, 4, 7), (0x0101, 4, 7)):
        regions = [player([h(0x32C, kind), h(0x1C, pid), h(0x3DC, value)])]
        vectors.append(run(0x691E2C, regions, [Stub(0x6A7BE8, regs=TC, args=2, pop=8)], ecx=PLAYER))
    for cls in (0, 1, 2, 3, 4, 5, 6, 8, 9, 10, 0x82, 0xFF, 0x04):
        vectors.append(run(0x691E54, [player([b(0x961, cls)])], [], ecx=PLAYER))
    for linked in (0, 1, 0xFFFFFFFF):
        for held in (0, OWNED):
            for value in (0x12345678, 0xFF, 0):
                regions = [player([(0x3C4, held), h(0x1C, 0x0102)]), (OWNED, build(0x40, seed=0x21))]
                stubs = [Stub(0x68BE84, ret=linked), Stub(0x69748C, args=2, ret=CREATED + value % 7)]
                vectors.append(run(0x691E80, regions, stubs, ecx=PLAYER, stack=[value]))
    for kind in (2, 1, 0, 0x0102):
        for flags in (0xFFFFFFFF, 0x00400000, 0x00000000, 0x12C45678):
            regions = [player([h(0x32C, kind), (0x33C, flags)])]
            vectors.append(run(0x692014, regions, [Stub(0x698678, regs=TC)], stack=[PLAYER]))
    for mask, pid, argument in ((0xFFFF, 3, 3), (0xFFFF, 3, 0x10003), (0x0F, 3, 0xFFFFFFFF), (0xFFFFFFFF, 0xFFFF, 0xFFFF),
                                (0xFFFFFFFF, 0xFFFF, 0xFFFFFFFF), (0, 0, 0x1234), (0x8000, 0x8000, 0x8000), (1, 2, 3)):
        regions = [player([h(0x1C, pid)])] + globals_regions(mask=mask)
        vectors.append(run(0x69204C, regions, [], ecx=PLAYER, stack=[argument]))
    for kind, pid in ((1, 3), (1, 0x8001), (0, 3), (2, 3), (0xFFFF, 3)):
        vectors.append(run(0x692068, [player([h(0x32C, kind), h(0x1C, pid)])], [Stub(0x6FF4AC, args=3)], ecx=PLAYER))
    for pid in (0, 7, 0xFFFF, 0x8001):
        vectors.append(run(0x69208C, [player([h(0x1C, pid)])], [Stub(0x8003E0, regs=TC, deref=[("ecx", 4)])], ecx=PLAYER))
    for flags in (0, 2, 0xFFFFFFFD, 0xFFFFFFFF, 0x102):
        vectors.append(run(0x6926BC, [player([(0x92C, flags)])], [], ecx=PLAYER))
    for entry in (0x6926D0, 0x6926DC):
        for value in (0, 1, 0xFFFFFFFF):
            vectors.append(run(entry, [player([(0x3C0, value)])], [], ecx=PLAYER))
    for handle, result in ((0, 0), (0x40400000, 1), (0xFFFFFFFF, 0x89ABCDEF)):
        vectors.append(run(0x6926E8, [], [Stub(0x82E1E8, args=1, ret=result)], stack=[handle]))
    for flags, result in ((0, 0), (0xFFFFFFFF, 1), (0x12345678, 0xDEADBEEF), (0x02000000, 2)):
        vectors.append(run(0x692804, [player([(0x30, flags)])], [Stub(0x7B52EC, regs=TC, args=2, pop=8, ret=result)], ecx=PLAYER))
    for flags in (0, 0x40000, 0xFFFBFFFF, 0xFFFFFFFF):
        vectors.append(run(0x6928A8, [player([(0x33C, flags)])], [], ecx=PLAYER))
    write("00691DFC_player_roster_member.json", vectors)
    return len(vectors)


# Fixture 3: the flag task factory and its callback.

def flag_task_vectors():
    """0x00691ECC creates the 0x24-byte vtable 0x00B39444 task; 0x00691F5C is the callback it stores at +0x20."""
    vectors = []
    for allocation in (TASK, 0):
        for pid in (0x0003, 0xFFFF, 0x8000):
            regions = [player([h(0x1C, pid)]), (TASK, build(0x40, seed=0x66))]
            stubs = [Stub(0x5CABA4, args=1, ret=allocation), Stub(0x8193CC, regs=TC, args=1, pop=4)]
            vectors.append(run(0x691ECC, regions, stubs, ecx=PLAYER))
    for target, flags in ((TASK, 0), (TASK, 0xFFFFFFFF), (TASK, 0x12345078), (0, 0)):
        vectors.append(run(0x691F5C, [(TASK, build(0x40, [(0x30, flags)], 0x66))], [], stack=[target]))
    write("00691ECC_player_roster_flag_task.json", vectors)
    return len(vectors)


# Fixture 4: the player table walks.

def players_regions(kinds, seed=0x5A):
    """Player blocks 0..n-1 with the given +0x32C types (and id 0x10 + index)."""
    return [player([h(0x32C, k), h(0x1C, 0x10 + i), (0, VTABLE)], seed, i) for i, k in enumerate(kinds)]


def table_vectors():
    """0x00691F70 counts the occupied slots; 0x006926F4 / 0x0069271C walk them; the rest are the lock / unlock subcommands."""
    vectors = []
    p = [PLAYER + PLAYER_STEP * i for i in range(4)]
    layouts = ([0] * 12, [1] * 12, [p[0]] + [0] * 11, [0] * 11 + [p[3]], [p[0], 0, p[1], 0, 0, p[2], 0, 0, 0, 0, p[3], 0],
               [0xFFFFFFFF, 0x80000000] + [0] * 9 + [1], [p[i % 4] for i in range(12)])
    for layout in layouts:
        vectors.append(run(0x691F70, [table(layout)], []))
    for layout in layouts[2:]:
        kinds = (1, 2, 0, 1)
        stubs = [Stub(CALLBACK, args=1, ret=[0x11, 0x22, 0x33, 0x44])]
        regions = [table(layout)] + players_regions(kinds)
        if layout[0] in (0xFFFFFFFF,):
            continue
        vectors.append(run(0x6926F4, regions, stubs, stack=[CALLBACK]))
        vectors.append(run(0x69271C, regions, stubs, stack=[CALLBACK]))
    regions = [table([0] * 12)] + players_regions((1, 1, 1, 1))
    vectors.append(run(0x6926F4, regions, [Stub(CALLBACK, args=1)], stack=[CALLBACK]))
    vectors.append(run(0x69271C, [table([p[0], p[1], p[2], p[3]] * 3)] + players_regions((1, 0xFFFF, 0x0101, 1)),
                       [Stub(CALLBACK, args=1, ret=7)], stack=[CALLBACK]))
    for entry in (0x692748, 0x69281C):
        for found, kind, local in ((p[0], 1, 3), (p[0], 2, 3), (p[0], 0, 0xFFFF), (0, 1, 3), (p[0], 0xFFFF, 0x12345678)):
            regions = players_regions((kind,)) + globals_regions(local_id=local)
            stubs = [EaxStub(0x68D5AC, regs=("edx",), ret=found), Stub(0x8003E0, regs=TC, deref=[("ecx", 4)])]
            vectors.append(run(entry, regions, stubs))
    for valid, found, flags in ((1, p[0], 0), (1, p[0], 4), (1, p[0], 0xFFFFFFFB), (1, p[0], 0x00200000), (0, p[0], 0),
                                (1, 0, 0), (0xFFFFFFFF, p[0], 0x12345671)):
        for word in (0x00030122, 0xFFFF2201):
            regions = [player([(0x33C, flags), (0x30, 0x01000001)]), (RECORD, build(0x20, [(0, word)], 0x99))]
            stubs = [Stub(0x6A9E70, regs=TC, deref=[("ecx", 4)], ret=valid), EaxStub(0x68D5AC, regs=("edx",), ret=found),
                     Stub(0x7B52EC, regs=TC, args=2, pop=8)]
            vectors.append(run(0x69278C, regions, stubs, stack=[RECORD]))
            vectors.append(run(0x692860, regions, [stubs[0], stubs[1]], stack=[RECORD]))
    regions = [player([(0x33C, 0x10)]), (RECORD, build(0x20, [(0, 0x00050123)], 0x99))]
    stubs = [Stub(0x6A9E70, regs=TC, deref=[("ecx", 4)], ret=1), EaxStub(0x68D5AC, regs=("edx",), ret=p[0]),
             Stub(0x7B52EC, regs=TC, args=2, pop=8, stores=[(p[0] + 0x33C, 0xFFFFFFFF)])]
    vectors.append(run(0x69278C, regions, stubs, stack=[RECORD]))
    for found, word, value in ((p[0], 0x0003, 0x12345678), (p[0], 0xFFFF, 0), (0, 0x0003, 1), (p[0], 0x8000, 0xFFFFFFFF)):
        regions = [player([(0, VTABLE)]), vtable_region(), (RECORD, build(0x20, [h(2, word), (4, value)], 0x99))]
        stubs = [EaxStub(0x68D5AC, regs=("edx",), ret=found), Stub(VIRTUAL30, regs=TC, args=1, pop=4)]
        vectors.append(run(0x6928C0, regions, stubs, stack=[RECORD]))
    write("00691F70_player_roster_table.json", vectors)
    return len(vectors)


# Fixture 5: the revival handler and its helpers.

def send_stub(length):
    """The 0x008003E0 subcommand stub, logging the record the caller built (length bytes)."""
    return Stub(0x8003E0, regs=TC, deref=[("ecx", length)])


def revival_vectors():
    """0x00692398..0x006926BC: the subcommand senders, the scape doll use and the respawn helpers."""
    vectors = []
    for kind in (2, 1, 0, 0xFFFF):
        for value in (0, 0x12345678):
            vectors.append(run(0x692398, [player([h(0x32C, kind), h(0x1C, 0x0A)])], [send_stub(8)], ecx=PLAYER, stack=[value]))
            vectors.append(run(0x69266C, [player([h(0x32C, kind), h(0x1C, 0x0A)])], [send_stub(8)], ecx=PLAYER, stack=[value | 0x81]))
    null = null_page([h(0x1C, 0x0B), h(0x32C, 2)])
    vectors.append(run(0x692398, [null], [send_stub(8)], ecx=0, stack=[0xCAFEBABE]))
    vectors.append(run(0x69266C, [null], [send_stub(8)], ecx=0, stack=[0x1FF]))

    def query_stubs(found):
        return [ItemQueryClearStub(0x5D6A3C, regs=TC), Stub(0x6A4E50, regs=TC, args=1, pop=4, deref=[(0, 0x14)], ret=found)]

    for found in ([0x40380000], [0, 0x40380010], [0, 0, 0x40380020], [0, 0, 0], [0xFFFFFFFF]):
        vectors.append(run(0x69248C, [player([(0xDF4, 0x40390000)])], query_stubs(found), ecx=PLAYER))

    def doll_stubs(found, entry, blocked, prepare_stores=()):
        return query_stubs(found) + [Stub(0x6A60DC, regs=TC, ret=entry), Stub(0x68FD74, regs=TC, stores=list(prepare_stores)),
                                     Stub(0x68FB8C, regs=TC, ret=blocked), send_stub(12), Stub(0x68DD44, regs=TC)]

    query_region = (QUERY, build(0x100, [(0xD8, 0x00010203)], 0x77))
    for kind in (2, 1, 0):
        for found, entry, blocked in (([0x40380000], QUERY, 0), ([0x40380000], QUERY, 1), ([0x40380000], 0, 0), ([0, 0, 0], QUERY, 0),
                                      ([0, 0, 0x40380000], QUERY, 0xFFFFFFFF)):
            regions = [player([h(0x32C, kind), (0x92C, 0x0000F0F0), (0xDF4, 0x40390000), h(0x1C, 0x05)]), query_region]
            vectors.append(run(0x6923DC, regions, doll_stubs(found, entry, blocked), ecx=PLAYER))
    regions = [player([h(0x32C, 1), (0x92C, 0xFFFFFFFF), (0xDF4, 0x40390000)]), query_region]
    vectors.append(run(0x6923DC, regions, doll_stubs([1], QUERY, 0, [(PLAYER + 0x32C, 0x00010002)]), ecx=PLAYER))
    null = null_page([h(0x1C, 0x0B), h(0x32C, 1), (0xDF4, 0x40390000), (0x92C, 0)])
    vectors.append(run(0x6923DC, [null, query_region], doll_stubs([1], QUERY, 0), ecx=0))
    for kind, held, ready, allocation in ((1, 0, 1, TASK), (1, 0, 1, 0), (1, 0, 0, TASK), (1, 5, 1, TASK), (2, 0, 1, TASK),
                                          (0, 0, 1, TASK), (0x0101, 0, 1, TASK)):
        regions = [player([h(0x32C, kind), (0x378, held), (0x620, ready), h(0x1C, 0x8002)]), (TASK, build(0x40, seed=0x66))]
        regions += globals_regions(task_parent=0x40501234)
        stubs = [Stub(0x5CABA4, args=1, ret=allocation), Stub(0x73F0EC, regs=TC, args=2, pop=8)]
        vectors.append(run(0x692510, regions, stubs, ecx=PLAYER))

    def respawn_stubs():
        return [send_stub(8), Stub(0x6AC7C4, args=1, ret=0x111), Stub(0x6AC7A4, args=1, ret=0x222), Stub(0x6986EC, args=3),
                Stub(0x7B48A0, ret=0x333), Stub(0x7B48B8, ret=0x444), Stub(0x7B4234, args=3)]

    for kind in (2, 1, 0):
        regions = [player([h(0x32C, kind), h(0x1C, 0x8003), (0x33C, 0x12345678), (0x3C0, 7)])] + globals_regions(held=0x40507777)
        vectors.append(run(0x6925D8, regions, respawn_stubs(), ecx=PLAYER))
    null = null_page([h(0x1C, 0x0B), h(0x32C, 2), (0x33C, 0xFFFFF7FF), (0x3C0, 5)])
    vectors.append(run(0x6925D8, [null] + globals_regions(), respawn_stubs(), ecx=0))
    write("00692398_player_roster_revival_helpers.json", vectors)
    handlers = handler_vectors()
    write("006920AC_player_roster_revival_handler.json", handlers)
    return len(vectors) + len(handlers)


def handler_vectors():
    """0x006920AC: the revival handler, one vector per path."""
    vectors = []
    record = (RECORD, build(0x40, [(0x24, 0x00000002)], 0x99))
    query_region = (QUERY, build(0x100, [(0xD8, 0x00010203)], 0x77))

    def body(kind=1, revive=7, flags=0x0000F00F, pid=0x0006):
        return player([(0, VTABLE), h(0x32C, kind), (0x3C0, revive), (0x92C, flags), (0xDF4, 0x40390000), h(0x1C, pid),
                       (0x33C, 0x0F0F0F0F), (0x378, 0), (0x620, 1)])

    def stubs(found=PLAYER, items=(0, 0, 0), entry=QUERY, blocked=0, room=0, mode=(0,), member=0, value=0, kind_word=0,
              flag=0, lobby=0, game=0, length=8, allocation=TASK):
        return [EaxStub(0x68D5AC, regs=("edx",), ret=found), ItemQueryClearStub(0x5D6A3C, regs=TC),
                Stub(0x6A4E50, regs=TC, args=1, pop=4, deref=[(0, 0x14)], ret=list(items)), Stub(0x6A60DC, regs=TC, ret=entry),
                Stub(0x68FD74, regs=TC), Stub(0x68FB8C, regs=TC, ret=blocked), send_stub(length), Stub(0x68DD44, regs=TC),
                Stub(0x687C48, ret=room), Stub(0x6A8EFC, regs=TC, ret=list(mode)), Stub(0x6A9248, regs=TC, ret=member),
                Stub(0x69ACD4, regs=TC), Stub(0x695444, regs=TC), Stub(0x6A8F7C, regs=TC, ret=value),
                Stub(0x7778D8, regs=TC, ret=0x5151), Stub(0x7BA9EC, args=1, ret=kind_word), Stub(0x6859A0, regs=TC, args=1, pop=4),
                Stub(0x6A8F8C, regs=TC, ret=flag), Stub(VIRTUAL108, regs=TC), Stub(0x688B8C, ret=lobby), Stub(0x7A61A4, ret=game),
                Stub(0x80C2A4, args=1, ret=0x4242), Stub(0x815590, regs=TC, args=2, pop=8), Stub(0x7A6114), Stub(0x7B41F4, args=1),
                Stub(0x6AC804, args=1, ret=0x804), Stub(0x6AC7D4, args=1, ret=0x7D4), Stub(0x6986EC, args=3),
                Stub(0x7B48C8, ret=0x48C8), Stub(0x7B48E0, ret=0x48E0), Stub(0x7B4234, args=3),
                Stub(0x6AC7C4, args=1, ret=0x7C4), Stub(0x6AC7A4, args=1, ret=0x7A4), Stub(0x7B48A0, ret=0x48A0), Stub(0x7B48B8, ret=0x48B8),
                Stub(0x5CABA4, args=1, ret=allocation), Stub(0x73F0EC, regs=TC, args=2, pop=8)]

    def regions(kind=1, revive=7, lobby_gate=1, online_gate=1, **fields):
        return [record, body(kind, revive, **fields), vtable_region(), query_region, (TASK, build(0x40, seed=0x66))] + \
            globals_regions(lobby_gate=lobby_gate, online_gate=online_gate, held=0x40508888, task_parent=0x40502222)

    def add(stub_list, region_list):
        vectors.append(run(0x6920AC, region_list, stub_list, stack=[RECORD]))

    add(stubs(found=0), regions())
    add(stubs(items=(0x40380000,), blocked=1, length=12), regions())
    add(stubs(items=(0x40380000,), blocked=0, length=12), regions())
    for room in (1, 0x80000000):
        add(stubs(room=room, mode=(1,)), regions())
        add(stubs(room=room, mode=(0x0102, 0x0302), member=0), regions())
        add(stubs(room=room, mode=(2, 2), member=1, value=5, kind_word=0, flag=3), regions())
    for value, kind_word, flag in ((0, 0, 0), (5, 0x1000, 1), (0x18000, 0x31000, 0xFF), (0x10000, 0, 0x100), (7, 0x2000, 2),
                                   (0xFFFF, 0x10000, 0x80)):
        add(stubs(room=1, mode=(0, 0), value=value, kind_word=kind_word, flag=flag), regions())
    add(stubs(room=1, mode=(3, 2), member=0, value=1, kind_word=0, flag=1), regions(kind=2))
    add(stubs(lobby=1), regions())
    for game, lobby_gate, online_gate in ((0, 1, 0), (10, 0, 1), (0x10A, 1, 0)):
        for kind in (1, 2):
            add(stubs(game=game), regions(kind=kind, revive=0, lobby_gate=lobby_gate, online_gate=online_gate))
            add(stubs(game=game), regions(kind=kind, revive=1, lobby_gate=lobby_gate, online_gate=online_gate))
    for game, lobby_gate, online_gate in ((0, 0, 1), (10, 1, 0), (0, 2, 2)):
        for kind, allocation in ((1, TASK), (1, 0), (2, TASK)):
            add(stubs(game=game, allocation=allocation), regions(kind=kind, lobby_gate=lobby_gate, online_gate=online_gate))
    return vectors


def generate(read):
    """Write the six fixtures."""
    IMAGE["read"] = read
    material_vectors()
    member_vectors()
    flag_task_vectors()
    table_vectors()
    revival_vectors()
