"""Batch 230, tag ci: 0x0066EAD8..0x0066F328, the proximity entry flag object (vtable 0xB35940), the player command relay object (0xB35998), the player range effect object (0xB35A20)
and the two tuning global initializers.

The callees outside the range are logging stubs. The player lookup at 0x0068D5A8 answers by the low nibble of its argument, so its stub table is the player list (kept in the vector under
"ret0068D5A8"). The debug draw no-op at 0x0061CDB0 is called with three or four arguments, so its stub prints four arguments (stack pointers relative to the first one logged) and, unless the third is
0xFFFF0000, the two records the first and third arguments point to. The point transform at 0x00830AA0 writes the direction record the vector lists under "xform". The in-range functions run for real in
the fixture.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, relative_word, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40200000
ENTRY = 0x40300000
PLAYER = 0x40600000
PLAYER_VTABLE = 0x40700000
COMMAND_FUNCTION = 0x0068A000
SPAWN = 0x40500000

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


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
    return (address, b"".join(dword(fb(v)) for v in values))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


class PlayerLookupStub(Stub):
    """0x0068D5A8: eax is the dword of the 16-entry return table selected by the low nibble of the argument."""

    def code(self, page):
        base = super().code(page)
        counter = page + 0x3C0
        body, tail = base[:0x380].rstrip(b"\xcc"), base[0x380:]
        marker = b"\x8b\x15" + struct.pack("<I", counter)
        at = body.index(marker)
        body = body[:at] + b"\x8b\x54\x24\x04\x83\xe2\x0f" + body[at + len(marker):]
        return body.ljust(0x380, b"\xcc") + tail


class DebugDrawStub(Stub):
    """0x0061CDB0: called with three or four arguments (the first and third point to 12 byte records, the third is 0xFFFF0000 for the line)."""

    def __init__(self):
        super().__init__(0x0061CDB0, args=4, deref=[(0, 12), (2, 12)], relative=True)

    def line(self, entry, frame=None):
        ident = struct.unpack_from("<I", entry, 0)[0]
        args = struct.unpack_from("<8I", entry, 0x0C)
        text = f"{ident:08x} " + " ".join(relative_word(a, frame) for a in args[:4]) + " +" + entry[0x2C:0x38].hex()
        if args[2] != 0xFFFF0000:
            text += " +" + entry[0x38:0x44].hex()
        return text


def player_list(*pointers):
    """A 16 entry player table (the stub indexes it by the low nibble of the slot)."""
    return list(pointers) + [0] * (16 - len(pointers))


def player_ptr(k):
    """The address of player k."""
    return PLAYER + 0x1000 * k


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0066EAD8_proximity_entry_flags.json", entry_flag_vectors())
    write("0066EC3C_proximity_entry_factory.json", entry_factory_vectors())
    write("0066ED60_player_range_tuning.json", tuning_vectors())
    write("0066ED80_player_command_relay.json", command_relay_vectors())
    write("0066EE90_player_range_effect_destructors.json", effect_destructor_vectors())
    write("0066EF04_player_range_effect_debug.json", effect_debug_vectors())
    write("0066F044_player_range_effect_push.json", effect_push_vectors())
    write("0066F2AC_player_range_effect_factory.json", effect_factory_vectors())


FLAGS = (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001)


# ----------------------------------------------------------------------------------------------------------------------
# The proximity entry flag object.

def entry_stubs(excluded=(0,), distance=(0,)):
    """The callees of 0x0066EAD8 and 0x0066EBDC outside the range."""
    return [Stub(0x814298, args=4), Stub(0x689410, regs=("ecx",), ret=[fb(v) for v in excluded]),
            Stub(0x7A9180, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=[fb(v) for v in distance])]


def entry_regions(entries, cells=None, player=None, slot=1):
    """The object (the four entry pointers at +0x90), the entry objects the flags list gives (None: no entry) and the target player."""
    object_cells = {0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x90: 0, 0x94: 0, 0x98: 0, 0x9C: 0, 0xA0: 0, 0xA4: 0}
    regions = []
    for k, flags in enumerate(entries):
        if flags is not None:
            object_cells[0x90 + 4 * k] = ENTRY + 0x100 * k
            regions.append((ENTRY + 0x100 * k, blob(0x20, {8: ("h", flags)})))
    object_cells.update(cells or {})
    regions.insert(0, (OBJ, blob(0xC0, object_cells)))
    regions.append(words(0xA9C4F4, slot))
    if player is not None:
        regions.append((player_ptr(1), blob(0x80, {0x38: 4.5, 0x3C: 5.5, 0x40: 6.5, 0x1C: ("h", player)})))
    return regions


def entry_flag_vectors():
    """0x0066EAD8, 0x0066EBA0 and 0x0066EBDC."""
    vectors = []
    present = player_list(0, player_ptr(1))
    in_range = [
        # (radius, distance, excluded, id, entries)
        (2.0, 3.0, 0, 0, [0x0004, 0, 0, 0]),
        (2.0, 3.0, 0, 2, [None, 0, 0x0000, 0xFFFF]),
        (2.0, 3.0, 0, 1, [0, None, 0, 0]),
        (-3.0, 8.0, 1, 3, [0, 0, 0, 0xFFFF]),
        (-3.0, 8.0, 1, 0, [None, 0, 0, 0]),
        (2.0, 3.0, 1, 2, [0, 0, 0x0004, 0]),
        (2.0, 3.9999, 0, 4, [0, 0, 0, 0]),
        (2.0, 0.0, 1, 5, [0, 0, 0, 0]),
    ]
    for k, (radius, distance, excluded, ident, entries) in enumerate(in_range):
        stubs = entry_stubs([excluded], [distance])
        stubs.append(PlayerLookupStub(0x68D5A8, args=1, ret=present))
        vectors.append(run(0x66EAD8, 199, entry_regions(entries, player=ident, slot=1 + 16 * (k % 3)), stubs, ecx=OBJ, stack=[fb(radius)]))
    outside = [
        (2.0, 4.0, [0, 0, 0, 0]),
        (2.0, 4.5, [0x0004, 0x0010, None, 0xFFF0]),
        (2.0, INF, [None, None, None, None]),
        (2.0, NAN, [0, 0xFFFB, 0x0004, 0]),
        (NAN, 1.0, [0, 0, 0, 0]),
        (-3.0, 9.0, [0x0000, 0x0004, 0, 0x8000]),
        (0.0, 0.0, [0, 0, 0, 0]),
        (float("inf"), INF, [0x0014, 0x0014, 0x0014, 0x0014]),
    ]
    for radius, distance, entries in outside:
        stubs = entry_stubs([0], [distance])
        stubs.append(PlayerLookupStub(0x68D5A8, args=1, ret=present))
        vectors.append(run(0x66EAD8, 199, entry_regions(entries, player=7), stubs, ecx=OBJ, stack=[fb(radius)]))
    for entries in ([0, 0x0004, None, 0xFFFF], [None] * 4, [0x0010, 0, 0, 0x0014]):
        stubs = entry_stubs()
        stubs.append(PlayerLookupStub(0x68D5A8, args=1, ret=player_list()))
        vectors.append(run(0x66EAD8, 199, entry_regions(entries), stubs, ecx=OBJ, stack=[fb(2.0)]))
    for index in (0, 1, 2, 3, 4):
        for entries in ([0, 0, 0, 0], [0x0004, 0xFFFF, 0x0010, None], [None, None, None, None]):
            regions = entry_regions(entries)
            vectors.append(run(0x66EBA0, 58, regions, [], ecx=OBJ, stack=[0xABCD0000 | index]))
            vectors.append(run(0x66EBDC, 95, regions, [Stub(0x814298, args=4)], ecx=OBJ, stack=[0xABCD0000 | index]))
    return vectors


def entry_factory_vectors():
    """0x0066EC3C."""
    vectors = []
    stubs = lambda alloc: [Stub(0x5CABA4, args=1, ret=[alloc]), Stub(0x7BA278, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)]
    regions = lambda selection: [(OBJ, blob(0xC0, {0x84: ("h", selection), 0xA8: 0x11111111, 0xAC: 0x22222222, 0xB0: 0x33333333})),
                                 words(0xACA350, 0x40400000), (0x9C9690, image(0x9C9690, 4)), (0xB35954, image(0xB35954, 4))]
    for selection in (0, 1, 4, 5, 0xFFFF, 3, 0x8000):
        vectors.append(run(0x66EC3C, 0x124, regions(selection), stubs(OBJ), stack=[SPAWN + selection]))
    vectors.append(run(0x66EC3C, 0x124, [words(0xACA350, 0x40400000)], stubs(0), stack=[SPAWN]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The tuning global initializers.

def tuning_vectors():
    """0x0066ED60 and 0x0066EE70."""
    vectors = []
    for seed in (0xEE, 0x00):
        regions = [(0xA8FD74, bytes([seed]) * 0x1C)]
        vectors.append(run(0x66ED60, 31, regions))
        vectors.append(run(0x66EE70, 31, regions))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The player command relay object.

def command_relay_vectors():
    """0x0066ED80, 0x0066EDA4, 0x0066EDF4 and 0x0066EE20."""
    vectors = []
    destroy = [Stub(0x8171E8, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in FLAGS:
        vectors.append(run(0x66ED80, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy, ecx=OBJ, stack=[flags]))
    vectors.append(run(0x66EDA4, 77, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy, ecx=OBJ))
    base = [Stub(0x8193CC, regs=("ecx",), args=1, pop=4)]
    for slot, value, parent in ((0, 0, 0), (1, 0x12345678, 0x40500000), (0xFFFF, 0xFFFFFFFF, 0x40600000), (0x1F3, 0x3F800000, 0x1)):
        vectors.append(run(0x66EDF4, 43, [(OBJ, blob(0x40))], base, ecx=OBJ, stack=[0xABCD0000 | slot, value, parent]))
    function = Stub(COMMAND_FUNCTION, regs=("ecx",), args=6, pop=0x18, st0=True, ret=[fb(1.5)])
    table = lambda *pointers: PlayerLookupStub(0x68D5A8, args=1, ret=player_list(*pointers))
    regions = lambda slot, value, flags, with_player=True: [(OBJ, blob(0x40, {0x1C: value, 0x20: ("h", slot), 8: ("h", flags)}))] + (
        [(player_ptr(1), blob(0x80, {0: PLAYER_VTABLE})), (PLAYER_VTABLE, blob(0x100, {0x60: COMMAND_FUNCTION}, seed=0))] if with_player else [])
    for slot, value, flags in ((1, 7, 0), (1, 0xFFFFFFFF, 0xFFFE), (0x11, 0, 0xFFFF), (1, 0x12345678, 0x0001), (2, 5, 0), (0, 5, 0xAAAA), (0x31, 0x3F800000, 0x8000)):
        vectors.append(run(0x66EE20, 79, regions(slot, value, flags), [table(0, player_ptr(1)), function], ecx=OBJ))
    vectors.append(run(0x66EE20, 79, regions(1, 9, 0x1234, False), [table(), function], ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The player range effect object.

def effect_destructor_vectors():
    """0x0066EE90 and 0x0066EEB4."""
    vectors = []
    destroy = [Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in FLAGS:
        vectors.append(run(0x66EE90, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy, ecx=OBJ, stack=[flags]))
    vectors.append(run(0x66EEB4, 77, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy, ecx=OBJ))
    return vectors


def effect_factory_vectors():
    """0x0066F2AC."""
    vectors = []
    for alloc, spawn in ((OBJ, SPAWN), (OBJ, 0), (0, SPAWN)):
        stubs = [Stub(0x5CABA4, args=1, ret=[alloc]), Stub(0x66F328, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(0x66F2AC, 124, [(OBJ, blob(0x9C)), words(0xACA350, 0x40400000)], stubs, stack=[spawn]))
    return vectors


def debug_regions(cells, scale=(2.0, 10.0)):
    """The object, the debug scale globals and the page the debug draw stub reads for its color argument."""
    return [(OBJ, blob(0xA0, cells)), words(0x939F70, *scale), (0xFFFF0000, bytes(0x100))]


def effect_debug_vectors():
    """0x0066EF04."""
    vectors = []
    stubs = lambda enabled: [Stub(0x4F7C84, ret=[enabled]), DebugDrawStub(), Stub(0x4FBF14, args=4)]
    base = {0x38: 1.5, 0x3C: 2.5, 0x40: -3.5, 0x68: 4.0, 0x90: 1.0, 0x94: 0.0, 0x98: 0.0}
    cases = [
        ({}, (2.0, 10.0)),
        ({0x68: 10.0, 0x90: 0.3, 0x94: -0.4, 0x98: 0.5}, (2.0, 10.0)),
        ({0x68: -1.5, 0x90: 0.0, 0x94: 0.0, 0x98: 0.0}, (2.0, 10.0)),
        ({0x68: 0.0}, (2.0, 10.0)),
        ({0x68: 123456.789, 0x38: -100.25, 0x3C: 7.0, 0x40: 1000.5, 0x90: -0.6, 0x94: 0.8, 0x98: 0.1}, (2.0, 10.0)),
        ({0x68: 4.0, 0x38: NAN}, (2.0, 10.0)),
        ({0x68: 3.0, 0x90: INF}, (2.0, 10.0)),
        ({0x68: 1.0, 0x90: 0.1, 0x94: 0.2, 0x98: 0.3}, (0.5, 3.0)),
        ({0x68: 1e-3, 0x38: 1e7, 0x3C: -1e7, 0x40: 3.4e38, 0x90: 1.0, 0x94: 1.0, 0x98: 1.0}, (2.0, 1e30)),
    ]
    for cells, scale in cases:
        merged = dict(base)
        merged.update(cells)
        vectors.append(run(0x66EF04, 317, debug_regions(merged, scale), stubs(1), ecx=OBJ))
    vectors.append(run(0x66EF04, 317, debug_regions(base), stubs(0), ecx=OBJ))
    vectors.append(run(0x66EF04, 317, debug_regions(base), stubs(0xFFFFFF00), ecx=OBJ))
    return vectors


def push_vector(first_second=(1, 1), players=(), dists=(0.0,), dots=(0.0,), mode=0, f68=2.0, f6c=5.0, f70=-7.5, globals_=(0.0, 10.0, 30.0), cells=None, xform=(0.0, 0.0, -1.0)):
    """One 0x0066F044 scenario; players is a tuple of (slot, x, z, word, flags) entries, dists and dots the successive callee results."""
    object_cells = {0x38: 3.0, 0x3C: 1.0, 0x40: -2.0, 0x68: f68, 0x6C: f6c, 0x70: f70, 0x88: 0x1234, 0x8C: mode, 0x90: 0xEEEEEEEE, 0x94: 0xEEEEEEEE, 0x98: 0xEEEEEEEE}
    object_cells.update(cells or {})
    regions = [(OBJ, blob(0xA0, object_cells)), words(0x939F64, *globals_)]
    table = [0] * 16
    for slot, x, z, word, flags in players:
        table[slot] = player_ptr(slot)
        regions.append((player_ptr(slot), blob(0x340, {0x38: x, 0x3C: 0.25, 0x40: z, 0x28: ("h", word), 0x33C: flags})))
    xform_bytes = b"".join(dword(fb(v)) for v in xform)
    stubs = [Stub(0x4F7C84, ret=list(first_second)), PlayerLookupStub(0x68D5A8, args=1, ret=table),
             Stub(0x7A9180, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=[fb(d) for d in dists]),
             Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
             Stub(0x830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, xform_bytes)]),
             Stub(0x82EB80, regs=("ecx",)),
             Stub(0x82F9E0, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)], st0=True, ret=[fb(d) for d in dots]),
             Stub(0x7BA924, regs=("ecx",), args=1, pop=4)]
    return run(0x66F044, 616, regions, stubs, ecx=OBJ, xform=[fb(v) for v in xform])


def effect_push_vectors():
    """0x0066F044."""
    v = []
    # Early exits: with the debug display off and every player outside (or absent) nothing but the lookups happens.
    v.append(push_vector((0, 0)))
    v.append(push_vector((0, 0), [(0, 10.0, 5.0, 0, 0), (2, 40.0, 40.0, 0, 0)], dists=[3000.0, 5000.0]))
    v.append(push_vector((0, 0), [(1, 3.0, 5.0, 0, 0)], dists=[2500.0]))
    v.append(push_vector((1, 0), [(1, 3.0, 5.0, 0, 0)], dists=[1.0]))
    # The display being on, or a player inside the doubled range, runs the transform and the per player pass.
    v.append(push_vector((0, 0), [(0, 6.0, 1.0, 0, 0)], dists=[100.0, 100.0], dots=[1.0]))
    v.append(push_vector((0, 0), [(0, 6.0, 1.0, 0, 0)], dists=[NAN, 100.0], dots=[1.0]))
    v.append(push_vector((0, 0), [(0, 6.0, 1.0, 0, 0)], dists=[2499.9, 399.9], dots=[-1.0]))
    v.append(push_vector((0, 1), [(0, 6.0, 1.0, 0, 0)], dists=[9000.0, 399.0], dots=[0.5]))
    v.append(push_vector((0, 1), players=[], dists=[1.0]))
    v.append(push_vector((1, 1), [(0, 6.0, 1.0, 0, 0)], dists=[399.0], dots=[0.0]))
    # The per player pass: distance against the inner range, the dot product against the threshold, both modes and the value conversions.
    for mode in (0, 0x10000, 0x10001):
        for dist, dot in ((100.0, 1.0), (100.0, -1.0), (100.0, 0.0), (100.0, NAN), (400.0, 1.0), (399.99, 0.0001), (NAN, 1.0)):
            v.append(push_vector((1, 1), [(0, 6.0, 1.0, 0x1111, 0x00000001)], dists=[dist], dots=[dot], mode=mode))
    for f6c, f70 in ((5.7, -7.5), (-5.7, 7.5), (40000.0, -40000.0), (32768.0, -32769.0), (1e10, -1e10), (NAN, NAN), (0.0, -0.0), (65535.5, 65536.5), (2147483647.0, -2147483648.0), (0.99, -0.99)):
        for mode in (0, 0x10000):
            for dot in (1.0, -1.0):
                v.append(push_vector((1, 1), [(0, 6.0, 1.0, 0x1111, 0)], dists=[100.0], dots=[dot], mode=mode, f6c=f6c, f70=f70))
    # Several players: slots 0 to 3 in turn, some absent, some outside.
    for mode in (0, 0x10000):
        v.append(push_vector((1, 1), [(0, 6.0, 1.0, 1, 0), (1, 7.0, 1.0, 2, 0xFFFFFFFF), (2, -3.0, 4.0, 3, 0x02000000), (3, 0.0, -9.0, 4, 0x80000000)],
                             dists=[100.0, 500.0, 50.0, 399.0], dots=[1.0, -1.0, 0.0, 2.0], mode=mode))
        v.append(push_vector((1, 1), [(1, 7.0, 1.0, 2, 0), (3, 0.0, -9.0, 4, 0)], dists=[10.0, 1000.0], dots=[-5.0, 5.0], mode=mode))
    # The range globals and object values.
    v.append(push_vector((0, 1), [(0, 6.0, 1.0, 0, 0)], dists=[1000.0, 99.0], dots=[3.0], f68=5.0, globals_=(1.5, 4.0, 2.0)))
    v.append(push_vector((0, 1), [(0, 6.0, 1.0, 0, 0)], dists=[1000.0, 99.0], dots=[3.0], f68=-5.0, globals_=(-1.5, 4.0, 2.0)))
    v.append(push_vector((1, 1), [(0, 6.0, 1.0, 0, 0)], dists=[100.0], dots=[0.3], cells={0x38: -0.5, 0x40: 1e9}, xform=(0.25, -0.5, 0.75)))
    return v
