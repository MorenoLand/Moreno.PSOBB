"""Batch 223, tag bt: 0x00661FC8..0x00662F6C, the range latch triggers (vtables 0x00B33F10, 0x00B33F4C, 0x00B33F88, 0x00B33FC4, 0x00B3403C, 0x00B34078 and 0x00B34088).

Constructors, the factories (0x0066210C, 0x00662C40 and 0x00662EF0 are not in functions.tsv), the check slots, the thread starters, the request task initializer and the
two task list lookups. The nullsub 0x0061CDB0 and every callee outside the range are stubs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OUT = 0x40300000
COLLIDERS = 0x40310000
HOLDER = 0x40320000
VTABLE = 0x40330000
LIST_HOLDER = 0x40340000
NODES = 0x40350000
PLAYERS = 0x40700000
NaN = 0x7FC00000
INF = 0x7F800000


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(v) for v in values))


def image(read, address, size, cells=None):
    """A region copied from the image with dword overrides by address."""
    data = bytearray(read(address, size))
    for target, value in (cells or {}).items():
        struct.pack_into("<I", data, target - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


DESCRIPTORS = 0x9C8844
DESCRIPTOR_ADDRESSES = [0x9C8848, 0x9C884C, 0x9C8850, 0x9C8854, 0x9C8858, 0x9C885C]


def descriptors(read, cells=None):
    """The descriptor words 0x009C8844..0x009C8868 from the image with overrides."""
    return image(read, DESCRIPTORS, 0x24, cells)


def collider_stubs():
    """The collider and registration callees of the constructors of the label button triggers."""
    return [Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B52C4, regs=("ecx",), args=2, pop=8), Stub(0x7B999C, args=1),
            Stub(0x7B4F54, regs=("ecx",))]


BASE = Stub(0x661EEC, regs=("ecx",), args=2, pop=8)


def label_regions(read, collider_y=1.5, offset=2.25, flags=0x1234, view=0x88, scalar=0, extra_cells=None):
    """The object, the collider record and the globals the label button constructors read."""
    cells = {0xA4: COLLIDERS, 0x6C: fbits(offset), 0x30: flags, 0x88: view}
    cells.update(extra_cells or {})
    return [(OBJ, blob(0x100, cells)), (COLLIDERS, blob(0x40, {4: collider_y if isinstance(collider_y, int) else fbits(collider_y), 0xC: fbits(scalar)})),
            descriptors(read), words(0xA95AA4, 0xAAAA0001), words(0xA95AA8, 0xBBBB0002)]


# ---------------------------------------------------------------------------------------------------------------------------------
# Constructors.

FLOAT_PAIRS = [(1.5, 2.25), (1e30, -1e30), (3.4e38, 3.4e38), (16777216.0, 1.0), (1.0, 1e-8), (-0.0, 0.0), (-0.0, -0.0), (-3.0, 1.0), (1e-45, 1e-45), (0.1, 0.2),
               (NaN, 1.0), (1.0, NaN), (INF, 1.0)]


def construct_vectors(read):
    """0x00662188, 0x0066244C, 0x0066259C, 0x00662748, 0x0066292C, 0x00662248 and 0x00662CBC."""
    vectors = []
    plain = [(0x662188, 39), (0x66244C, 39), (0x66259C, 48), (0x662748, 78)]
    for entry, size in plain:
        for k, offset in enumerate([0x11111111, 0x40000000, 0]):
            regions = [(OBJ, blob(0x100, {0x6C: offset, 0: 0x22222222, 4: 0x33333333})), descriptors(read, {a: 0x7000 + i * 0x111 + k for i, a in enumerate(DESCRIPTOR_ADDRESSES)})]
            vectors.append(run(read, entry, size, regions, [BASE], ecx=OBJ, stack=[0x6000 + k, 0x5000 + k]))
    for k, task in enumerate([0xA1B2C3D4, 0, 0xFFFFFFFF]):
        regions = [(OBJ, blob(0x100, {0: 0x22222222, 4: 0x33333333})), descriptors(read, {0x9C8860: 0x7100 + k})]
        vectors.append(run(read, 0x66292C, 35, regions, [Stub(0x8193CC, regs=("ecx",), args=1, pop=4)], ecx=OBJ, stack=[task]))
    for k, (collider_y, offset) in enumerate(FLOAT_PAIRS):
        flags = [0x1234, 0, 0xFFFFFFFF, 0x40000000, 0x80000000][k % 5]
        a = fbits(collider_y) if isinstance(collider_y, float) else collider_y
        b = fbits(offset) if isinstance(offset, float) else offset
        regions = label_regions(read, a, 0, flags)
        regions[0] = (OBJ, blob(0x100, {0xA4: COLLIDERS, 0x6C: b, 0x30: flags}))
        vectors.append(run(read, 0x662248, 169, regions, [BASE] + collider_stubs(), ecx=OBJ, stack=[0x6000 + k, 0x5000 + k]))
    for k, (collider_y, offset) in enumerate(FLOAT_PAIRS[:5]):
        for view in [0x88, 0x7FFFFFFF, 1, 2, 0, 0xFFFFFFFF, 0x80000000]:
            if k and view in (0x7FFFFFFF, 2, 0xFFFFFFFF, 0x80000000):
                continue
            regions = label_regions(read, collider_y, offset, 0xF0F0F0F0, view)
            vectors.append(run(read, 0x662CBC, 251, regions, [BASE] + collider_stubs(), ecx=OBJ, stack=[0x6000 + k, 0x5000 + k]))
    write("00662188_trigger_constructors.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# Factories.

def factory_vectors(read):
    """The nine factories: the six that report the id, the three that do not."""
    vectors = []
    # (entry, size, constructor stubs, regions of the constructor, reports the id)
    simple = [BASE]
    full = [BASE] + collider_stubs()
    table = [(0x661FC8, 149, [Stub(0x661EC4, regs=("ecx",), args=2, pop=8)], True, False), (0x66210C, 0x7B, simple, False, False), (0x6621B0, 149, simple, True, False),
             (0x6622F4, 149, full, True, True), (0x662474, 149, simple, True, False), (0x6625CC, 149, simple, True, False), (0x662798, 161, simple, True, False),
             (0x662C40, 0x7B, full, False, True), (0x662EF0, 0x7B, [Stub(0x662F6C, regs=("ecx",), args=2, pop=8)], False, False)]
    for entry, size, stubs, reports, real_constructor in table:
        for k, (alloc, id_word) in enumerate([(OBJ, 0xBEEF), (OBJ, 0), (0, 0), (0x40A00000, 0xFFFF)]):
            if alloc == 0x40A00000 and entry not in (0x661FC8, 0x66210C):
                continue
            extra = {}
            cells = {0xA4: COLLIDERS, 0x6C: fbits(1.0), 0x88: 5}
            body = bytearray(blob(0x100, cells))
            struct.pack_into("<H", body, 0xA, id_word)
            regions = [(OBJ, bytes(body)), words(0xA8FA80, 0x40400000 + k), words(OUT, 0x77777777), descriptors(read), words(0xA95AA4, 0xAAAA0001), words(0xA95AA8, 0xBBBB0002)]
            if real_constructor:
                regions.append((COLLIDERS, blob(0x40, {4: fbits(0.5), 0xC: fbits(2.0)})))
            if alloc == 0x40A00000:
                regions.append((alloc, bytes(body)))
            stack = [0x6000 + k, OUT] if reports else [0x6000 + k]
            allocation = returns(extra, 0x5CABA4, [alloc], args=1)
            vectors.append(run(read, entry, size, regions, [allocation] + stubs, stack=stack, **extra))
    write("00661FC8_trigger_factories.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The button checks.

def button_vectors(read):
    """0x00662060 and 0x00662AB4."""
    vectors = []
    for entry, size in [(0x662060, 171), (0x662AB4, 186)]:
        def vector(player=PLAYERS, slot=3, locked=0, busy=0, state=0, controller=0, pressed=0, mask=0x20, radius=1.0):
            extra = {}
            stubs = [returns(extra, 0x68D5A8, [player], args=1), returns(extra, 0x689410, [locked], regs=("ecx",)), returns(extra, 0x68CEC0, [busy], regs=("ecx",)),
                     Stub(0x688D3C, regs=("ecx",)), Stub(0x693684, regs=("ecx",)), returns(extra, 0x694C6C, [controller]),
                     returns(extra, 0x7C1160, [pressed], regs=("ecx",), args=1, pop=4), returns(extra, 0x661DA8, [state], regs=("ecx",), args=1, pop=4),
                     Stub(0x6946A8, args=2)]
            regions = [(OBJ, blob(0x100, {0xAC: fbits(radius)})), words(0xA9C4F4, slot), words(0xA0F674, mask)]
            return run(read, entry, size, regions, stubs, ecx=OBJ, **extra)

        vectors.append(vector(player=0))
        for locked in [1, 0x100, 0xFFFFFFFF]:
            vectors.append(vector(locked=locked))
        for busy in [1, 2, 0x80000000]:
            vectors.append(vector(busy=busy))
        for state in [0, 1, 2, 3, 4, 0xFFFFFFFF, 0x80000000]:
            vectors.append(vector(state=state, pressed=1))
        for pressed in [0, 1, 2, 0xFFFFFFFF, 0x80000000]:
            vectors.append(vector(pressed=pressed))
        for controller in [0, 1, 3, 0x7FFFFFFF, 0xFFFFFFFF, 0x30000000]:
            vectors.append(vector(controller=controller, pressed=1))
        for mask in [0, 0x20, 0xFFFFFFFF]:
            vectors.append(vector(mask=mask, pressed=1))
        vectors.append(vector(radius=float("nan"), state=1))
        vectors.append(vector(slot=0xFFFFFFFF, locked=1))
    write("00662060_trigger_buttons.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The range checks.

def player_region(index, state, position):
    """A player record: the state word at +0x32C and the position at +0x38."""
    address = PLAYERS + index * 0x1000
    body = bytearray(blob(0x400, {}))
    struct.pack_into("<I", body, 0x32C, state)
    for k, value in enumerate(position):
        struct.pack_into("<I", body, 0x38 + 4 * k, value if isinstance(value, int) else fbits(value))
    return (address, bytes(body))


def range_vectors(read):
    """0x006623F4, 0x0066250C and 0x00662664."""
    vectors = []
    pos = lambda index: (float(index), 0.5, -float(index))

    def players(index_states):
        """Player pointers for the 12 slots (zero where the state is None)."""
        return [PLAYERS + i * 0x1000 if index_states.get(i) is not None else 0 for i in range(12)]

    # 0x006623F4: any player in state 3 within the radius.
    def any_vector(states, distances, radius=2.0, raw_radius=None):
        extra = {}
        pointers = players(states)
        regions = [(OBJ, blob(0x100, {0xAC: fbits(radius) if raw_radius is None else raw_radius, 0x38: fbits(9.0)}))]
        regions += [player_region(i, s, pos(i)) for i, s in states.items() if s is not None]
        stubs = [returns(extra, 0x68D5A8, pointers, args=1), returns(extra, 0x78EA2C, [fbits(d) for d in distances], args=2, st0=True, deref=[(0, 12), (1, 12)])]
        return run(read, 0x6623F4, 85, regions, stubs, ecx=OBJ, **extra)

    everyone = {i: 3 for i in range(12)}
    vectors.append(any_vector({}, [0.0] * 12))
    vectors.append(any_vector(everyone, [100.0] * 12))
    vectors.append(any_vector(everyone, [3.0] * 12))
    vectors.append(any_vector(everyone, [4.0] * 12))
    vectors.append(any_vector(everyone, [4.0000005] * 12))
    vectors.append(any_vector(everyone, [3.9999995] * 12))
    vectors.append(any_vector(everyone, [float("nan")] * 12))
    vectors.append(any_vector({0: 1, 1: 2, 2: 4, 3: 0xFFFF, 4: 0x10003, 5: 3}, [100.0, 100.0, 1.0, 1.0, 1.0, 1.0]))
    vectors.append(any_vector({0: 1, 7: 3}, [1.0, 2.0, 3.0]))
    vectors.append(any_vector({11: 3}, [100.0, 1.0]))
    vectors.append(any_vector({3: 3, 4: 3}, [100.0, 3.5]))
    vectors.append(any_vector({3: 3}, [-1.0], radius=0.0))
    vectors.append(any_vector({3: 3}, [0.0], radius=0.0))
    vectors.append(any_vector({3: 3}, [1.0], raw_radius=NaN))
    vectors.append(any_vector({3: 3}, [1.0], radius=-2.0))
    vectors.append(any_vector({3: 3}, [1.0], radius=1e30))
    vectors.append(any_vector({3: 3}, [1e38], radius=1e30))
    vectors.append(any_vector({3: 0xFFFF8003}, [1.0]))

    # 0x0066250C: the local player in range of the object, then any other within the second radius of the local player.
    def companion_vector(local_slot, first, seconds, radius=2.0, second_radius=3.0, local=PLAYERS + 5 * 0x1000, present=None):
        extra = {}
        present = list(range(12)) if present is None else present
        pointers = [PLAYERS + i * 0x1000 if i in present else 0 for i in range(12)]
        regions = [(OBJ, blob(0x100, {0xAC: fbits(radius), 0xBC: fbits(second_radius), 0x38: fbits(9.0)})), words(0xA9C4F4, local_slot)]
        regions += [player_region(i, 3, pos(i)) for i in range(12)]
        stubs = [returns(extra, 0x68D5A8, ([local] if local != 0 else [0]) + pointers, args=1),
                 returns(extra, 0x78EA2C, [fbits(first)] + [fbits(v) for v in seconds], args=2, st0=True, deref=[(0, 12), (1, 12)])]
        return run(read, 0x66250C, 141, regions, stubs, ecx=OBJ, **extra)

    vectors.append(companion_vector(5, 1.0, [100.0] * 12, local=0))
    vectors.append(companion_vector(5, 4.0, [1.0] * 12))
    vectors.append(companion_vector(5, 4.0000005, [1.0] * 12))
    vectors.append(companion_vector(5, float("nan"), [1.0] * 12))
    vectors.append(companion_vector(5, 1.0, [100.0] * 12))
    vectors.append(companion_vector(5, 1.0, [100.0] * 4 + [9.0]))
    vectors.append(companion_vector(5, 1.0, [100.0] * 4 + [10.0]))
    vectors.append(companion_vector(5, 1.0, [100.0] * 4 + [8.9999]))
    vectors.append(companion_vector(5, 1.0, [100.0] * 10 + [1.0, 1.0]))
    vectors.append(companion_vector(5, 1.0, [100.0] * 12, present=[5]))
    vectors.append(companion_vector(5, 1.0, [1.0] * 12, present=[5, 7]))
    vectors.append(companion_vector(0, 1.0, [1.0] * 12, present=[0, 3]))
    vectors.append(companion_vector(11, 1.0, [100.0] * 12, present=[11, 0]))
    vectors.append(companion_vector(12, 1.0, [100.0] * 12, local=PLAYERS))
    vectors.append(companion_vector(0xFFFFFFFF, 1.0, [100.0] * 12, local=PLAYERS))
    vectors.append(companion_vector(5, 1.0, [float("nan")] * 12))
    vectors.append(companion_vector(5, 1.0, [0.0] * 12, second_radius=0.0))
    vectors.append(companion_vector(5, 1.0, [-1.0] * 12, second_radius=0.0))
    vectors.append(companion_vector(5, 1.0, [4.0] * 12, second_radius=2.0))

    # 0x00662664: the request record.
    def request_vector(state, local_slot, local, distances, present=None, radius=2.0, second=(0x111, 0x222, 0x333), flag=0x55555555):
        extra = {}
        present = list(range(12)) if present is None else present
        pointers = [PLAYERS + i * 0x1000 if i in present else 0 for i in range(12)]
        regions = [(OBJ, blob(0x100, {0xAC: fbits(2.0), 0xBC: fbits(radius), 0xC0: second[0], 0xC4: second[1], 0xC8: second[2], 0x38: fbits(9.0)})),
                   words(0xA9C4F4, local_slot), words(0xA8FA84, 0x1, 0x2, 0x3, flag)]
        regions += [player_region(i, 3, pos(i)) for i in range(12)]
        stubs = [returns(extra, 0x661DA8, [state], regs=("ecx",), args=1, pop=4), returns(extra, 0x68D5A8, [local] + pointers, args=1),
                 returns(extra, 0x78EA50, [fbits(v) for v in distances], args=2, st0=True, deref=[(0, 12), (1, 12)])]
        return run(read, 0x662664, 189, regions, stubs, ecx=OBJ, **extra)

    for state in [0, 2, 3, 0xFFFFFFFF, 1]:
        vectors.append(request_vector(state, 5, PLAYERS + 5 * 0x1000, [1.0] * 12))
    vectors.append(request_vector(1, 5, 0, [1.0] * 12))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [1.0] * 12))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [100.0] * 12))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [4.0] * 12))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [3.9999995] * 12))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [float("nan")] * 12))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [100.0] * 3 + [1.0] * 9, present=[5, 3, 4, 8]))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [1.0, 100.0], present=[5, 6, 7], second=(0xAA, 0xBB, 0xCC)))
    vectors.append(request_vector(1, 0, PLAYERS, [100.0] * 12, present=[0, 11]))
    vectors.append(request_vector(1, 11, PLAYERS + 11 * 0x1000, [100.0] * 12, present=[11, 0, 1]))
    vectors.append(request_vector(1, 12, PLAYERS, [100.0] * 12, present=[0, 1]))
    vectors.append(request_vector(1, 0xFFFFFFFF, PLAYERS, [1.0] * 12, present=[0]))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [0.0] * 12, radius=0.0))
    vectors.append(request_vector(1, 5, PLAYERS + 5 * 0x1000, [-1.0] * 12, radius=0.0))
    write("006623F4_trigger_ranges.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The slot hooks, the release and the thread starters.

def slot_vectors(read):
    """0x0066238C, 0x00662DB8 (range notifications), 0x00662724 (release), 0x0066283C and 0x00662858 (request steps), 0x00662B70 and 0x00662E20 (thread starters)."""
    vectors = []
    slot = 0x7BA468
    for entry, scale_address in [(0x66238C, 0x939020), (0x662DB8, 0x939010)]:
        def notify(visible=1, radius=3.0, scale=None, height=5.0, raw_radius=None, raw_height=None, vtable_slot=slot):
            extra = {}
            vt = list(struct.unpack("<24I", read(0xB3403C, 0x60)))
            vt[9] = vtable_slot
            regions = [(OBJ, blob(0x100, {0: VTABLE, 0xAC: fbits(radius) if raw_radius is None else raw_radius, 0xA4: COLLIDERS})),
                       (COLLIDERS, blob(0x40, {0xC: fbits(height) if raw_height is None else raw_height})), (VTABLE, struct.pack("<24I", *vt)),
                       image(read, scale_address, 4, {scale_address: fbits(scale)} if scale is not None else None)]
            stubs = [returns(extra, vtable_slot, [visible], regs=("ecx",), args=2, pop=8), Stub(0x61CDB0, args=3)]
            return run(read, entry, 104, regions, stubs, ecx=OBJ, **extra)

        for visible in [1, 0, 2, 0xFFFFFFFF, 0x80000000]:
            vectors.append(notify(visible=visible))
        for radius in [0.0, 3.0, -2.5, 1e30, 3.4e38, 0.1, 16777217.0]:
            vectors.append(notify(radius=radius, scale=0.3))
        for height in [0.0, 5.0, -7.5, 1e30, 3.4e38, 1e-40]:
            vectors.append(notify(height=height, scale=1.7))
        for raw in [NaN, INF, 0xFF800000, 0x80000000]:
            vectors.append(notify(raw_radius=raw))
            vectors.append(notify(raw_height=raw))
        vectors.append(notify(scale=3.4e38, radius=3.0))

    def release(holder, word, label, thread):
        extra = {}
        regions = [(OBJ, blob(0x100, {0xB0: label})), words(0xA95AA0, holder)]
        if holder:
            regions.append((holder, blob(0x40, {8: word})))
        return run(read, 0x662724, 36, regions, [returns(extra, 0x6BC86C, [thread], args=1)], ecx=OBJ, **extra)

    for word in [0, 1, 0x8000, 0xFFFF, 0x12340000, 0xABCD0002, 0xFFFFFFFE]:
        vectors.append(release(HOLDER, word, 0x1234, 0x40500000))
    vectors.append(release(0, 0, 0, 0))
    vectors.append(release(0, 0x1234, 0xFFFFFFFF, 0xFFFFFFFF))

    def request(flag, record=(0x111, 0x222, 0x333)):
        regions = [words(0xA8FA84, *record), words(0xA8FA90, flag)]
        return run(read, 0x66283C, 25, regions, [Stub(0x7B3D2C, args=2, deref=[(1, 12)])])

    for flag in [0, 1, 2, 0xFFFFFFFF, 0x100, 0x80000000]:
        vectors.append(request(flag))
    vectors.append(request(1, (0xDEAD, 0xBEEF, 0xF00D)))

    def step(flag, holder):
        regions = [words(0xA8FA80, holder), words(0xA8FA90, flag)]
        return run(read, 0x662858, 26, regions, [Stub(0x817574, regs=("ecx",))])

    for flag in [0, 1, 0xFFFFFFFF, 7]:
        vectors.append(step(flag, 0x40600000))
        vectors.append(step(flag, 0))

    for entry in (0x662B70, 0x662E20):
        def spawn(holder_word, thread_holder, alloc, label=0x44, shared=0x40380000, task_parent=0x40390000):
            extra = {}
            regions = [(OBJ, blob(0x100, {0xBC: thread_holder, 0xB0: label})), words(0xA95AA0, shared), words(0xACA384, task_parent)]
            if shared:
                regions.append((shared, blob(0x40, {8: holder_word})))
            stubs = [returns(extra, 0x5CABA4, [alloc], args=1), Stub(0x6BC800, regs=("ecx",), args=2, pop=8), Stub(0x8172D4, regs=("ecx",), args=1, pop=4)]
            return run(read, entry, 207, regions, stubs, ecx=OBJ, **extra)

        for word in [0, 0xFFFF, 0x12340000, 0x8002]:
            vectors.append(spawn(word, 0x40370000, 0x40800000))
        vectors.append(spawn(0, 0, 0x40800000))
        vectors.append(spawn(0, 0x40370000, 0))
        vectors.append(spawn(0, 0xFFFFFFFF, 0x40800000, label=0xFFFFFFFF))
        vectors.append(spawn(0, 0x40370000, 0x40800000, shared=0))
        vectors.append(spawn(0, 0, 0, shared=0))
    write("0066238C_trigger_slots.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The request tasks and the task list lookups.

def task_vectors(read):
    """0x00662874 (request task creation), 0x00662950 (mark by id) and 0x00662A0C (find by id)."""
    vectors = []
    first, second = 0x40A00000, 0x40A10000
    for k, (a, b) in enumerate([(first, second), (0, second), (first, 0), (0, 0)]):
        extra = {}
        regions = [words(0xA8FA80, 0x11111111), words(0xACA350, 0x40280000 + k), (first, blob(0x40)), (second, blob(0x40)), descriptors(read)]
        stubs = [returns(extra, 0x5CABA4, [a, b], args=1), Stub(0x8193CC, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(read, 0x662874, 182, regions, stubs, **extra))

    descriptor_values = [0x9C8848, 0x9C884C, 0x9C8850, 0x9C8854, 0x9C8858, 0x9C885C]

    def list_regions(read, nodes, head=True):
        """A task list of nodes (descriptor, flags, id, key) chained through +0x10."""
        regions = [words(0xA8FA80, LIST_HOLDER), (LIST_HOLDER, blob(0x40, {0x18: NODES if (head and nodes) else 0})), descriptors(read, {a: 0x7000 + i * 0x111 for i, a in enumerate(DESCRIPTOR_ADDRESSES)})]
        for i, (descriptor, flags, ident, key) in enumerate(nodes):
            body = bytearray(blob(0x40))
            struct.pack_into("<I", body, 4, 0x7000 + descriptor * 0x111 if descriptor is not None else 0x6FFF)
            struct.pack_into("<I", body, 8, flags)
            struct.pack_into("<H", body, 0xA, ident)
            struct.pack_into("<H", body, 0x1C, key)
            struct.pack_into("<I", body, 0x10, NODES + (i + 1) * 0x100 if i + 1 < len(nodes) else 0)
            regions.append((NODES + i * 0x100, bytes(body)))
        return regions

    def mark(ident, nodes, head=True):
        return run(read, 0x662950, 185, list_regions(read, nodes, head), stack=[ident])

    def find(arg, nodes, head=True):
        return run(read, 0x662A0C, 166, list_regions(read, nodes, head), stack=[arg])

    for ident in [5, 0, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 0x10005, 6]:
        vectors.append(mark(ident, [(1, 0x1000, 5, 0x44), (2, 0x2000, 6, 0x45)]))
    for descriptor in range(6):
        vectors.append(mark(7, [(descriptor, 0x1234FFF0, 7, 0)]))
    for descriptor in [None]:
        vectors.append(mark(7, [(descriptor, 0x1234, 7, 0), (3, 0x2468, 7, 0)]))
    vectors.append(mark(9, [(5, 0xFFFF0000, 3, 0), (4, 0x10, 9, 0), (0, 0x20, 9, 0)]))
    vectors.append(mark(9, [(5, 0, 1, 0), (4, 0, 2, 0), (0, 0, 3, 0)]))
    vectors.append(mark(1, [(0, 0, 1, 0)], head=False))
    vectors.append(mark(1, []))
    vectors.append(mark(0xFFFF, [(2, 0xFFFFFFFF, 0xFFFF, 0)]))
    vectors.append(mark(0xFFFF, [(2, 0x8000, 0xFFFE, 0)]))

    for arg in [5, 0x45, 0xFFFF, 0x10045, 0xFFFF0045, 0, 0x46, 0x47]:
        vectors.append(find(arg, [(1, 0, 0, 0x44), (2, 0, 0, 0x45), (None, 0, 0, 0x46), (5, 0, 0, 0xFFFF), (0, 0, 0, 0)]))
    for descriptor in range(6):
        vectors.append(find(0x50, [(descriptor, 0x1234, 3, 0x50)]))
    vectors.append(find(0x50, [(None, 0, 0, 0x50), (3, 0, 0, 0x50)]))
    vectors.append(find(0x50, [(3, 0, 0, 0x4F)]))
    vectors.append(find(0x50, [(3, 0, 0, 0x50)], head=False))
    vectors.append(find(0x50, []))
    write("00662874_trigger_tasks.json", vectors)
    return len(vectors)


def generate(read):
    """Write every fixture of this module."""
    counts = {}
    for name in ("construct_vectors", "factory_vectors", "button_vectors", "range_vectors", "slot_vectors", "task_vectors"):
        counts[name] = globals()[name](read)
    print("vector counts:", counts)
