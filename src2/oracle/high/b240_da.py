"""Batch 240, tag da: 0x0067E4C4..0x006807E0, the slot code overlay object (vtable 0xB38328) with its spawner, and the Estlla blast object (vtable 0xB38418) tuning initializer, loader, deleting destructor,
destructor, resource release and per-frame step.

Callees outside the range are logging stubs, except 0x006A8354 (the slot code of a record, a 21-byte leaf that reads one word), which runs for real in the fixture and is computed from the record bytes by the test host; the functions inside the range run for real (the spawner runs the team test and the constructor, the deleting destructor runs the destructor). The stubs cannot compute
what the original's callees return from their arguments, so each vector walks the same flow in Python (the Script class) to list the return values the stubs give in call order. The local arrays of the
spawner live on the machine stack and print as "stack"; the vector keeps the lists under "retXXXXXXXX" for the replay. The x87 control word is the 53-bit one the original runs with and every float vector
stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import STUB_PAGE, STUBS, Stub as PlainStub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
IMAGE = {}

OBJ = 0x40200000
ENTITY = 0x40220000
RECORDS = 0x40230000
PLAYERS = [0x40240000 + 0x1000 * k for k in range(4)]
LISTED = [0x40250000 + 0x100 * k for k in range(4)]
LISTED_VTABLE = 0x40260000
FOUND_ENTITY = 0x40270000
LINKS = 0x40280000
COUNTS = 0x40290000
STANDALONE_RECORDS = 0x402A0000
FN_NOTICE = 0x0068A300

TABLE = 0xA90400
ROW = 0x24
LOCAL = 0xA9C4F4
PARENT = 0xACA344
LIST_START = 0xAAE168
LIST_COUNT = 0xAAE164
LIST = 0xAAD720
NAN = 0x7FC00000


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


WIDE = 0x41400000
WIDE_ENTRIES = 0x200


class Stub(PlainStub):
    """A logging stub whose return list lives in a wide table (the plain one holds sixteen entries); the last return repeats after the list ends."""

    def wide_base(self, page):
        """The address of this stub's wide table (the call counter follows it)."""
        return WIDE + 0x1000 * ((page - STUBS) // STUB_PAGE)

    def code(self, page):
        """The stub body with its table and counter moved to the wide area."""
        plain = bytearray(super().code(page))
        base = self.wide_base(page)
        old_table, old_counter = struct.pack("<I", page + 0x380), struct.pack("<I", page + 0x3C0)
        body = bytes(plain[:0x380]).replace(old_counter, struct.pack("<I", base + WIDE_ENTRIES * 4)).replace(old_table, struct.pack("<I", base))
        return body + bytes(plain[0x380:])

    def wide_memory(self, page):
        """The wide table and the zero counter, as unrecorded memory."""
        values = (self.ret + [self.ret[-1]] * WIDE_ENTRIES)[:WIDE_ENTRIES]
        return (self.wide_base(page), b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in values) + bytes(0x10))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), registers=None, **extra):
    """One scenario under the x87 control word the original runs with; every stub's non-zero return list is kept for the replay."""
    patches = []
    for index, stub in enumerate(stubs):
        while len(stub.ret) > 1 and stub.ret[-1] == stub.ret[-2]:
            stub.ret.pop()
        if len(stub.ret) > WIDE_ENTRIES:
            raise ValueError("too many returns for stub %08X" % stub.ident)
        patches.append(stub.wide_memory(STUBS + STUB_PAGE * index))
        if any(stub.ret):
            extra["ret%08X" % stub.ident] = list(stub.ret)
    values = dict(FPU)
    values.update(registers or {})
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=values, patches=patches, **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0067E4C4_slot_code_overlay.json", overlay_vectors())
    write("006800D0_estlla_blast.json", estlla_vectors())


def sx16(value):
    """The sign-extended low word."""
    value &= 0xFFFF
    return value - 0x10000 if value & 0x8000 else value


def real_code(word):
    """What 0x006A8354 returns for the code word at +2 of a record."""
    code = sx16(word)
    if 0 <= code < 6:
        return code
    return -1 if code == -1 else 0


# ----------------------------------------------------------------------------------------------------------------------
# The slot code overlay object.

class World:
    """What the stubs know: the players of each slot, their teams, the records and the entity list."""

    def __init__(self, **kw):
        self.records = kw.get("records", [(0, 1), (1, 1), (2, 2), (3, 3)])
        self.players = dict(kw.get("players", {0: PLAYERS[0], 1: PLAYERS[1], 2: PLAYERS[2], 3: PLAYERS[3]}))
        self.team = dict(kw.get("team", {}))
        self.entity_slot = kw.get("entity_slot", 1)
        self.local = kw.get("local", 0)
        self.states = kw.get("states", [0, 0, 0, 0])
        self.player_dword = dict(kw.get("player_dword", {}))
        self.player_float = dict(kw.get("player_float", {}))
        self.player_row = dict(kw.get("player_row", {}))
        self.listed = kw.get("listed", [])
        self.list_start = kw.get("list_start", 0)
        self.list_count = kw.get("list_count", len(self.listed))
        self.alloc = kw.get("alloc", OBJ)
        self.found_entity = kw.get("found_entity", FOUND_ENTITY)
        self.links = kw.get("links", None)
        self.record_pad = kw.get("record_pad", 0xEE)
        self.counts = kw.get("counts", [0, 0, 0, 0])

    def team_of(self, pointer):
        """The team value 0x007BA980 gives for an entity."""
        return self.team.get(pointer, 1)


class Script:
    """The return values of the callee stubs in call order, from walking the original's flow."""

    def __init__(self, world):
        self.w = world
        self.players, self.teams, self.codes, self.entities, self.links, self.allocs = [], [], [], [], [], []

    def player(self, slot):
        pointer = self.w.players.get(slot, 0)
        self.players.append(pointer)
        return pointer

    def team(self, pointer):
        value = self.w.team_of(pointer)
        self.teams.append(value & 0xFFFFFFFF)
        return sx16(value)

    def code(self, word):
        value = real_code(word)
        self.codes.append(value & 0xFFFFFFFF)
        return value

    def entity(self):
        self.entities.append(self.w.found_entity)
        return self.w.found_entity

    def link(self):
        self.links.append(LINKS if self.w.links is not None else 0)

    def alloc(self):
        self.allocs.append(self.w.alloc)
        return self.w.alloc

    def peer(self, slot, first_id):
        """0x0067E97C."""
        w = self.w
        if w.local == first_id:
            return True
        local_player = self.player(w.local)
        if not local_player:
            return False
        team = self.team(local_player)
        player = self.player(slot)
        if not player:
            return False
        if w.player_dword.get(local_player, 0x11111111) != w.player_dword.get(player, 0x11111111):
            return False
        return team == self.team(player)

    def construct(self, slot, records, flag):
        """0x0067E9E0; records are (id, code word) pairs."""
        w = self.w
        self.player(slot)
        for _, word in records:
            if self.code(word) == -1:
                break
            self.code(word)
        owner = self.player(slot)
        entity = self.entity()
        for index in range(w.list_count):
            listed = w.listed[index] if index < len(w.listed) else None
            if listed is not None and not (listed["flags"] & 0x40000000):
                self.team(entity)
        if owner and self.player(w.local):
            self.link()
        if flag and self.player(slot):
            self.team(self.w.players[slot])

    def spawn(self):
        """0x0067E4C4."""
        w = self.w
        compact = []
        for rid, word in w.records:
            player = self.player(rid)
            if not player:
                continue
            if self.team(player) != self.team(ENTITY):
                continue
            if self.code(word) == -1:
                continue
            compact.append((rid, real_code(word) & 0xFFFF))
            self.code(word)
        compact += [(0xFFFF, 0xFFFF)] * (4 - len(compact))
        grouped = [compact[0], (0xFFFF, 0xFFFF), (0xFFFF, 0xFFFF), (0xFFFF, 0xFFFF)]
        group = 0
        for index in range(1, 4):
            if self.code(compact[index][1]) == -1:
                group += 1
            else:
                first = self.code(grouped[group][1])
                second = self.code(compact[index][1])
                if first != second:
                    group += 1
            grouped[group] = compact[index]
        active = False
        for slot in range(4):
            if slot == w.entity_slot:
                continue
            player = self.player(slot)
            if not player:
                continue
            if self.team(player) != self.team(ENTITY):
                continue
            if w.states[w.player_row.get(player, slot)] != 0:
                active = True
        if active:
            return
        if self.peer(w.entity_slot, grouped[0][0]):
            if self.alloc():
                self.construct(w.entity_slot, grouped, 1)
        else:
            for _, word in grouped:
                if self.code(word) == -1:
                    break
            if self.alloc():
                self.construct(w.entity_slot, grouped, 0)


def overlay_stubs(world, script):
    """The stubs of the overlay functions' callees with the lists the script gathered."""
    return [
        Stub(0x0068D5A8, args=1, ret=script.players or [0]),
        Stub(0x007BA980, regs=("ecx",), ret=script.teams or [0]),
        Stub(0x00858736, args=5, pop=0x14),
        Stub(0x008586D6, args=4, pop=0x10, deref=[(0, 0x60)]),
        Stub(0x005CABA4, args=1, ret=script.allocs or [world.alloc]),
        Stub(0x008193CC, args=1, regs=("ecx",), pop=4),
        Stub(0x007B4D18, args=1, ret=script.entities or [world.found_entity]),
        Stub(FN_NOTICE, args=6, regs=("ecx",), pop=0x18, st0=True),
        Stub(0x00814EE4),
        Stub(0x007181B8, args=1),
        Stub(0x00814298, args=4, deref=[(1, 12)]),
        Stub(0x0067CE7C),
        Stub(0x0067D134),
        Stub(0x005BCEE4, args=3),
        Stub(0x0069B6C0, args=1, ret=script.links or [0]),
        Stub(0x0069B5AC, args=2),
    ]


def overlay_regions(world, records_at=RECORDS):
    """The memory of one overlay vector."""
    regions = []
    data = bytearray(blob(0x60, seed=world.record_pad))
    for index, (rid, word) in enumerate(world.records):
        struct.pack_into("<HH", data, index * 0x18, rid & 0xFFFF, word & 0xFFFF)
    regions.append((records_at, bytes(data)))
    regions.append((ENTITY, blob(0x40, {0x1C: ("h", world.entity_slot)})))
    for slot, pointer in sorted(world.players.items()):
        if pointer:
            regions.append((pointer + 0x1C, struct.pack("<H", world.player_row.get(pointer, slot))))
            regions.append((pointer + 0x38, struct.pack("<3I", 0x41200000 + slot, 0x41300000 + slot, 0x41400000 + slot)))
            regions.append((pointer + 0x3F0, dword(world.player_dword.get(pointer, 0x11111111))))
            regions.append((pointer + 0x520, dword(fb(world.player_float.get(pointer, 0.0)))))
    regions.append((OBJ, blob(0x100)))
    table = bytearray(0x90)
    for row, state in enumerate(world.states):
        struct.pack_into("<I", table, row * ROW + 0x20, state)
    regions.append((TABLE, bytes(table)))
    regions.append((LOCAL, dword(world.local)))
    regions.append((PARENT, dword(0x40001234)))
    regions.append((LIST_START, dword(world.list_start)))
    regions.append((LIST_COUNT, dword(world.list_count)))
    slots = bytearray(0x40)
    for index, listed in enumerate(world.listed):
        if listed is not None:
            struct.pack_into("<I", slots, 4 * (world.list_start + index), LISTED[index])
            regions.append((LISTED[index], blob(0x40, {0: LISTED_VTABLE, 0x28: ("h", listed["team"]), 0x30: listed["flags"]})))
    regions.append((LIST, bytes(slots)))
    regions.append((LISTED_VTABLE, blob(0x80, {0x60: FN_NOTICE})))
    regions.append((LINKS, struct.pack("<8H", *(world.links or [0] * 8))))
    regions.append((COUNTS, struct.pack("<4I", *world.counts)))
    return regions


def overlay_run(entry, size, world, script, stack, ecx=0, registers=None, records_at=RECORDS, **extra):
    """One overlay vector."""
    return run(entry, size, overlay_regions(world, records_at), overlay_stubs(world, script), ecx=ecx, stack=stack, registers=registers, **extra)


def spawn_vector(**kw):
    """0x0067E4C4 with the world of kw."""
    world = World(**kw)
    script = Script(world)
    script.spawn()
    return overlay_run(0x67E4C4, 1198, world, script, [RECORDS, ENTITY])


def construct_vector(slot=1, flag=1, size=0x64, **kw):
    """0x0067E9E0 on the records of the world."""
    world = World(**kw)
    script = Script(world)
    script.construct(slot, world.records, flag)
    return overlay_run(0x67E9E0, 1167, world, script, [slot, STANDALONE_RECORDS, COUNTS, flag, size], ecx=OBJ, records_at=STANDALONE_RECORDS)


def peer_vector(slot=1, **kw):
    """0x0067E97C with eax the slot and edx the records."""
    world = World(**kw)
    script = Script(world)
    script.peer(slot, world.records[0][0])
    return overlay_run(0x67E97C, 97, world, script, [], registers={"eax": slot, "edx": STANDALONE_RECORDS}, records_at=STANDALONE_RECORDS, eaxIn=slot)


def overlay_vectors():
    """0x0067E4C4..0x0067EE6F."""
    vectors = []
    P = PLAYERS
    # the spawner: the team test through the local slot id, then through the players
    vectors.append(spawn_vector())
    vectors.append(spawn_vector(local=3))
    vectors.append(spawn_vector(local=3, player_dword={P[3]: 0x22222222}))
    vectors.append(spawn_vector(local=3, team={P[3]: 2}))
    vectors.append(spawn_vector(local=3, players={0: P[0], 1: P[1], 2: P[2]}))
    vectors.append(spawn_vector(local=3, players={0: P[0], 2: P[2], 3: P[3]}))
    vectors.append(spawn_vector(local=3, alloc=0))
    vectors.append(spawn_vector(alloc=0))
    # a teammate with a running overlay stops it; other teams, absent players and idle rows do not
    vectors.append(spawn_vector(states=[0, 0, 2, 0]))
    vectors.append(spawn_vector(states=[0, 0, 1, 0], team={P[2]: 3}))
    vectors.append(spawn_vector(states=[1, 0, 0, 1], players={0: P[0], 1: P[1]}))
    vectors.append(spawn_vector(states=[0, 0, 0, 0]))
    vectors.append(spawn_vector(states=[0, 0, 0, 3], player_row={P[3]: 3}))
    # the record filter: an absent player, another team, the code of -1, a code out of range
    vectors.append(spawn_vector(records=[(0, 1), (9, 1), (2, 2), (3, 3)]))
    vectors.append(spawn_vector(records=[(0, 1), (1, 1), (2, 0xFFFF), (3, 3)], team={P[1]: 2}))
    vectors.append(spawn_vector(records=[(0, 0xFFFF), (1, 0xFFFF), (2, 0xFFFF), (3, 0xFFFF)]))
    vectors.append(spawn_vector(records=[(0, 7), (1, 0x8000), (2, 5), (3, 0)]))
    vectors.append(spawn_vector(records=[(0, 4), (1, 4), (2, 4), (3, 4)]))
    vectors.append(spawn_vector(records=[(0, 1), (1, 2), (2, 3), (3, 4)], local=2))
    vectors.append(spawn_vector(records=[(0, 1), (1, 2), (2, 1), (3, 2)], local=2, player_dword={P[2]: 5}))
    vectors.append(spawn_vector(records=[(3, 2), (2, 2), (1, 3), (0, 3)], local=0, entity_slot=2))
    vectors.append(spawn_vector(records=[(0, 2), (1, 2), (2, 0xFFFF), (3, 0xFFFF)], local=2, players={0: P[0], 1: P[1], 2: P[2], 3: 0}))
    vectors.append(spawn_vector(records=[(1, 5), (1, 5), (1, 5), (1, 5)], local=3, player_dword={P[3]: 1}))
    # the constructor through the spawner: the entity list, the notice amounts, the owner and the links
    listed = [{"team": 1, "flags": 0}, {"team": 2, "flags": 0}, {"team": 1, "flags": 0x40000000}, None]
    vectors.append(spawn_vector(listed=listed, list_count=4, list_start=0))
    vectors.append(spawn_vector(listed=listed, list_count=4, list_start=2, local=3, player_dword={P[3]: 9}))
    vectors.append(spawn_vector(listed=listed, list_count=0))
    vectors.append(spawn_vector(links=[3, 0, 0xFFFF, 0, 1, 0, 0xFFFF, 0]))
    vectors.append(spawn_vector(links=[0xFFFF, 0, 5, 0, 1, 0, 2, 0], local=3, player_dword={P[3]: 7}))
    vectors.append(spawn_vector(player_float={P[1]: 12.75}))
    vectors.append(spawn_vector(player_float={P[1]: -3.5}, local=3, player_dword={P[3]: 3}))
    vectors.append(spawn_vector(player_float={P[1]: 3.0e9}))
    vectors.append(spawn_vector(player_float={P[1]: -3.0e9}))
    vectors.append(spawn_vector(player_float={P[1]: NAN}))
    vectors.append(spawn_vector(player_float={P[1]: 2147483648.0}))
    vectors.append(spawn_vector(player_float={P[1]: -2147483648.0}))
    # the constructor on its own
    for flag in (0, 1):
        for codes in ([1, 2, 3, 4], [1, 0xFFFF, 3, 4], [0xFFFF, 0, 0, 0], [2, 3, 0xFFFF, 5], [7, 0x8001, 0, 0xFFFF]):
            records = [(k, c) for k, c in enumerate(codes)]
            vectors.append(construct_vector(flag=flag, records=records, counts=[0, 1, 2, 3]))
    vectors.append(construct_vector(flag=1, players={0: P[0], 2: P[2]}, counts=[0xFFFFFFFF, 0, 0, 5]))
    vectors.append(construct_vector(flag=0, players={0: P[0]}, entity_slot=1, local=1, counts=[1, 1, 1, 1]))
    vectors.append(construct_vector(flag=1, local=2, players={0: P[0], 1: P[1], 3: P[3]}))
    vectors.append(construct_vector(flag=1, links=[0, 0, 1, 0, 1, 0, 0xFFFF, 0], records=[(1, 1), (0, 2), (3, 3), (2, 4)], counts=[0, 0, 0, 0]))
    vectors.append(construct_vector(flag=1, records=[(1, 1), (7, 2), (3, 3), (2, 4)], states=[2, 2, 2, 2], counts=[1, 2, 3, 4]))
    vectors.append(construct_vector(flag=0, records=[(0, 1), (1, 2), (2, 3), (3, 4)], states=[1, 0, 2, 3], counts=[1, 2, 3, 4], size=0x1F4))
    vectors.append(construct_vector(flag=1, records=[(0, 1), (1, 2), (0xFFFF, 0xFFFF), (3, 3)], list_start=1, list_count=3,
                                    listed=[{"team": 1, "flags": 0}, {"team": 1, "flags": 0}, {"team": 3, "flags": 0}], team={FOUND_ENTITY: 3}))
    # the team test on its own
    vectors.append(peer_vector(local=0, records=[(0, 1), (1, 1), (2, 1), (3, 1)]))
    vectors.append(peer_vector(local=5, records=[(0, 1), (1, 1), (2, 1), (3, 1)], players={1: P[1]}))
    vectors.append(peer_vector(local=0, records=[(0xFFFF, 1), (1, 1), (2, 1), (3, 1)], players={0: P[0]}))
    vectors.append(peer_vector(local=0, records=[(0xFFFF, 1), (1, 1), (2, 1), (3, 1)], players={0: P[0], 1: P[1]}, player_dword={P[1]: 3}))
    vectors.append(peer_vector(local=0, records=[(0xFFFF, 1), (1, 1), (2, 1), (3, 1)], team={P[1]: 4}))
    vectors.append(peer_vector(local=0, records=[(0xFFFF, 1), (1, 1), (2, 1), (3, 1)], team={P[1]: 0x1FFFF}))
    vectors.append(peer_vector(local=0, slot=3, records=[(0xFFFF, 1), (1, 1), (2, 1), (3, 1)]))
    vectors.append(peer_vector(local=0x10000, records=[(0, 1), (1, 1), (2, 1), (3, 1)], players={1: P[1]}))
    return vectors


ARCHIVE = 0x40300000
AURA = 0x40310000
FN_SLOT = 0x0068A400
OWNER_EVENT = 0x40320000
VTABLE_SLOT = 0xB3844C
RESOURCE = 0x40330000


def estlla_cells(base, cells, size=0x200):
    """An object region with (offset: value) cells."""
    return (base, blob(size, cells))


def tuning_vectors():
    """0x006800D0."""
    return [run(0x6800D0, 31, [(0xA90490, bytes([0xEE] * 12))]),
            run(0x6800D0, 31, [(0xA90490, struct.pack("<3I", 1, 2, 3))])]


def loader_vectors():
    """0x006800F0."""
    vectors = []
    for alloc in (ARCHIVE, 0):
        for seed in (0xEE, 0x5A):
            regions = [(0xA90400, bytes([seed] * 0xE0)), (0xA9049C, dword(0x11112222))]
            stubs = [Stub(0x008581C5, args=1, ret=[alloc]), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x0078B184, args=2)]
            vectors.append(run(0x6800F0, 290, regions, stubs))
    return vectors


def destructor_vectors():
    """0x00680214, 0x00680238 and 0x006802A0."""
    vectors = []
    for slot in (FN_SLOT, 0x0067CB70):
        for entry, size, stack in ((0x680238, 101, []), (0x680214, 33, [0]), (0x680214, 33, [1]), (0x680214, 33, [2]), (0x680214, 33, [3]), (0x680214, 33, [0xFFFFFFFF])):
            regions = [(OBJ, blob(0x40)), (VTABLE_SLOT, dword(slot))]
            stubs = [Stub(slot, regs=("ecx",)), Stub(0x0067CC20, regs=("ecx",)), Stub(0x0067C61C, regs=("ecx",)), Stub(0x005C2F74, args=1)]
            vectors.append(run(entry, size, regions, stubs, ecx=OBJ, stack=stack))
    for held in (0, RESOURCE, 0xFFFFFFFF):
        regions = [(0xA904CC, dword(held)), (RESOURCE, blob(0x40))]
        vectors.append(run(0x6802A0, 30, regions, [Stub(0x0044BBAC, regs=("ecx",), args=1, pop=4)]))
    return vectors


def step_vector(tick=0, started=0, mode=0, id_word=0x12, byte_word=0, fade=0.0, entity=True, alloc=AURA, aura_tick=None, flash_tick=None, entity_y=5.5, other=None):
    """0x006805EC on an object that has run `tick` ticks."""
    cells = {0x1A0: tick, 0x19C: started, 0xB8: ("h", mode), 0x17C: ("h", id_word), 0x14C: ("h", byte_word), 0x180: fade, 0x190: ("h", 0x7777)}
    cells.update(other or {})
    regions = [estlla_cells(OBJ, cells)]
    if entity:
        regions.append((OWNER_EVENT, blob(0x60, {0x38: 0x41200000, 0x3C: entity_y, 0x40: 0xC0A00000})))
    regions.append((AURA, blob(0xD0)))
    extra = {}
    stores_aura = [(OBJ + 0x1A0, aura_tick)] if aura_tick is not None else []
    stores_flash = [(OBJ + 0x1A0, flash_tick)] if flash_tick is not None else []
    if aura_tick is not None:
        extra["auraTick"] = aura_tick
    if flash_tick is not None:
        extra["flashTick"] = flash_tick
    stubs = [Stub(0x0067C7D8, regs=("ecx",)), Stub(0x007AA094, regs=("ecx",)), Stub(0x0067CC34, regs=("ecx",)),
             Stub(0x006807E0, regs=("ecx",), stores=stores_flash), Stub(0x0067C75C, regs=("ecx",), args=1, pop=4), Stub(0x0067D660, regs=("ecx",), args=1, pop=4),
             Stub(0x007B4D18, args=1, ret=[OWNER_EVENT if entity else 0]), Stub(0x005CABA4, args=1, ret=[alloc]),
             Stub(0x0068327C, regs=("ecx",), args=4, pop=0x10, deref=[(2, 12)], stores=stores_aura), Stub(0x008144B0, args=5)]
    return run(0x6805EC, 497, regions, stubs, ecx=OBJ, **extra)


def estlla_vectors():
    """0x006800D0..0x006807DD."""
    vectors = tuning_vectors() + loader_vectors() + destructor_vectors()
    # the aura at tick 0x32: once, with and without the entity, a failed allocation, an entity height that rounds
    vectors.append(step_vector(tick=0x31))
    vectors.append(step_vector(tick=0x31, entity=False))
    vectors.append(step_vector(tick=0x31, alloc=0))
    vectors.append(step_vector(tick=0x31, started=1))
    vectors.append(step_vector(tick=0x31, entity_y=1.0e-9))
    vectors.append(step_vector(tick=0x31, entity_y=-100.25))
    vectors.append(step_vector(tick=0x31, entity_y=NAN))
    vectors.append(step_vector(tick=0x31, aura_tick=0x63, mode=1))
    vectors.append(step_vector(tick=0x31, aura_tick=0x10, mode=1))
    # the restart at tick 0x64
    for mode in (1, 0, 2, 0xFFFF, 0x8001):
        vectors.append(step_vector(tick=0x63, mode=mode))
    vectors.append(step_vector(tick=0x63, mode=1, started=1, byte_word=0xF1))
    # the end flash at 90, the fade after 105
    vectors.append(step_vector(tick=89))
    vectors.append(step_vector(tick=88))
    vectors.append(step_vector(tick=89, flash_tick=200, fade=2.5))
    vectors.append(step_vector(tick=89, flash_tick=50, fade=2.5, started=1))
    for tick in (103, 104, 105, 106, 500):
        for fade in (2.5, -1.0, -0.5, -1.5, 0.0, NAN, 0x7F800000, 0xFF800000, -0.0):
            vectors.append(step_vector(tick=tick, fade=fade, started=1 if tick == 104 else 0))
    # the tick counter wraps, the byte at +0x14C wraps and the sound plays while the started flag is set
    for tick in (0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 0, 1):
        vectors.append(step_vector(tick=tick, byte_word=0xFFF5, started=1))
    for byte_word in (0, 0xF1, 0xFF, 0x1234):
        vectors.append(step_vector(tick=10, byte_word=byte_word))
    return vectors
