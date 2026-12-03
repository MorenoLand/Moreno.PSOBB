"""Batch 228, tag cd: 0x0066B5E4..0x0066C458 (without the big function at 0x0066B9E0), the field trigger marker object (vtable 0x00B35440).

0x0066B5E4 (scene mode global), 0x0066B5F8 (the marker update), 0x0066C254 (host condition), 0x0066C268 (slot channel reset), 0x0066C2AC (resource release),
0x0066C340 (inactive test) and 0x0066C38C (the marker draw). Every callee outside the range is a logging stub; the functions inside run for real.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
WIDGET = 0x40700000
REFERENCE = 0x40400000
PLAYERS = [0x40500000 + 0x1000 * k for k in range(4)]
NaN = 0x7FC00000
TAG = 0x5A5A1234
GATE = 0x7BA468
EFFECT = 0x40800000
SLOT = 0x00010003


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE, base=0):
    """A region body of size bytes; cells maps an address (minus base) to a dword or ("h", value) to a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        offset -= base
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host as call_XXXXXXXX."""
    values = [v & 0xFFFFFFFF for v in values]
    extra["call_%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


def marker(cells=None):
    """A marker body with recognizable fields (state 1, two entries)."""
    base = {0: 0xB35440, 0x1C: ("h", 0x1234), 0x38: fb(10.0), 0x3C: fb(2.0), 0x40: fb(-4.0), 0x60: 0x4000, 0xAC: fb(10.0), 0xB0: 0, 0xC0: 0, 0xC8: 0x77,
            0xD4: 0, 0xD8: 0x66, 0xE2: ("h", 0), 0xE4: ("h", 1), 0x1A8: 1, 0x1AC: 0, 0x1B0: 7, 0x1B4: 0, 0x1B8: 2, 0x1C4: 50, 0x1C8: 0, 0x1CC: 0, 0x1D4: 0}
    for index in range(4):
        base[0xE8 + 0x30 * index] = 0xA0 + index
    base.update(cells or {})
    return blob(0x1E0, base)


def widget_body(flags=0):
    """A widget body whose flag word at +0x84 starts as flags."""
    return blob(0x100, {0x84: ("h", flags)})


def player_body(flags=0, tag=TAG):
    """A player character's cells: position at +0x38, flag dword at +0x33C and tag at +0x3F0."""
    return (flags, tag)


def player_regions(address, body):
    """The regions of one player character: the position, the flag dword and the tag."""
    flags, tag = body
    return [(address + 0x38, blob(0x10, {0: fb(1.0), 4: fb(2.0), 8: fb(3.0)})), (address + 0x33C, dword(flags)), (address + 0x3F0, dword(tag))]


def globals_regions(read, slot=SLOT, enable=1, rows=None, mode=0xCAFE0001):
    """The globals the marker functions read."""
    cells = {0xA8FCF8: 0x40900000, 0xA8FCFC: 0x40900010, 0xA8FD00: 0x1357, 0xA8FD08: 0x40900020, 0xA8FD10: 0x40900030}
    table = {0xAAE780 + 80 * index: value for index, value in enumerate(rows or [fb(0.5), fb(0.25), fb(0.1), fb(-1.0)])}
    return [(0xA9C4F4, dword(slot)), (0xA8FCF8, blob(0x1C, cells, base=0xA8FCF8)), (0xA48A54, dword(REFERENCE)), (REFERENCE + 0x178, blob(0x10, {0: fb(5.0), 4: fb(6.0), 8: fb(7.0)})),
            (0x9C9558, dword(enable)), (0xAAFCA0, dword(TAG)), (0xAAB1F4, dword(mode)), *[(a, dword(v)) for a, v in sorted(table.items())],
            image(read, 0x939BB8, 4), image(read, 0x939C00, 4)]


def stubs(extra, mode=0xB, cond=0, in_range=(1,), connected=1, effect=EFFECT, widget=WIDGET, players=None, active=0, row=0, distances=(1.0,), gate=1):
    """Every callee outside the range."""
    players = list(PLAYERS) if players is None else players
    return [
        returns(extra, 0x7A61A4, [mode]),
        returns(extra, 0x4DB8E0, [cond]),
        Stub(0x718078, args=1),
        returns(extra, 0x68D5A8, players, args=1),
        Stub(0x694C24, regs=("ecx",), args=1, pop=4),
        Stub(0x73D160, regs=("ecx",)),
        Stub(0x7127B0, regs=("ecx",)),
        Stub(0x66B4D8, regs=("ecx",), args=1, pop=4),
        Stub(0x717D48),
        Stub(0x717ED8, args=1),
        returns(extra, 0x716BA0, [active], args=1),
        Stub(0x791748, args=1),
        returns(extra, 0x694C6C, [row]),
        returns(extra, 0x64CBB4, list(in_range), regs=("ecx",), args=1, pop=4),
        Stub(0x64CC10, regs=("ecx",), args=1, pop=4),
        Stub(0x814298, args=4),
        returns(extra, 0x52CF54, [connected]),
        Stub(0x8003E0, regs=("ecx",), deref=[("ecx", 6)]),
        returns(extra, 0x73CD8C, [effect], args=2),
        returns(extra, 0x79317C, [0x40A00000], args=1),
        returns(extra, 0x73EC50, [0x40A10000, 0x40A20000], args=1),
        Stub(0x73CE70, regs=("ecx",), args=3, pop=12),
        Stub(0x73D148, regs=("ecx",), args=1, pop=4),
        Stub(0x73D170, regs=("ecx",)),
        Stub(0x73D0B0, regs=("ecx",), args=3, pop=12),
        Stub(0x717D68),
        Stub(0x717F08, args=1),
        returns(extra, 0x714AB0, [widget], args=2, deref=[(1, 8)]),
        Stub(0x714D34, regs=("ecx",), args=2, pop=8, deref=[(0, 0x30)]),
        Stub(0x714D7C, regs=("ecx",), args=2, pop=8),
        Stub(0x714DF8, regs=("ecx",), args=2, pop=8),
        returns(extra, 0x78EA50, [fb(d) if isinstance(d, float) else d for d in distances], args=2, deref=[(0, 12), (1, 12)], st0=True),
        returns(extra, GATE, [gate], regs=("ecx",), args=2, pop=8),
        Stub(0x82D7B0),
        Stub(0x82DA80),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x835068),
        Stub(0x835090, regs=("ecx",)),
        Stub(0x82DBAC),
        Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4),
        Stub(0x82DAB0),
        Stub(0x835078),
    ]


def helper_vectors(read):
    """0x0066B5E4, 0x0066C254, 0x0066C268, 0x0066C2AC and 0x0066C340."""
    vectors = []
    for mode in (0xB, 0xA, 0, 0x10B):
        for value in (0xCAFE0001, 0):
            extra = {}
            vectors.append(run(read, 0x0066B5E4, 19, globals_regions(read, mode=value), stubs(extra, mode=mode), **extra))
    for cond in (0, 1, 0x80000000):
        extra = {}
        vectors.append(run(read, 0x0066C254, 18, [], stubs(extra, cond=cond), ecx=OBJ, **extra))
    for slot in (3, 0x12345, 0xFFFF):
        for players in ([PLAYERS[0]], [0]):
            extra = {}
            vectors.append(run(read, 0x0066C268, 67, player_regions(PLAYERS[0], player_body()), stubs(extra, players=players), ecx=OBJ, stack=[slot], **extra))
    for effect, held, widget in ((1, 1, 1), (0, 0, 0), (0, 1, 0), (1, 0, 1), (1, 1, 0)):
        for active in (0, 1, 0x80):
            for slot in (SLOT, 0xFFFF0000):
                extra = {}
                cells = {0x1CC: EFFECT * effect, 0xB0: 0x40860000 * held, 0x1C8: WIDGET * widget}
                if (effect, held, widget) != (1, 1, 1) and slot != SLOT:
                    continue
                vectors.append(run(read, 0x0066C2AC, 147, [(OBJ, marker(cells))] + globals_regions(read, slot=slot), stubs(extra, active=active), ecx=OBJ, **extra))
    rows = [fb(0.5), fb(0.25), fb(0.1), fb(-1.0)]
    for cond in (0, 1):
        for row in (0, 1, 2, 3):
            for value in (fb(0.5), fb(0.25), fb(0.2499), fb(-1.0), NaN, 0x7F800000, 0xFF800000, 0x80000000, 0x00000001, fb(1.0e30)):
                if cond == 0 and (row, value) != (0, fb(0.5)):
                    continue
                table = list(rows)
                table[row] = value
                for in_range in (0, 1, 0xFFFF0000):
                    if value not in (fb(0.5), fb(0.25), NaN, fb(-1.0)) and in_range == 0xFFFF0000:
                        continue
                    extra = {}
                    vectors.append(run(read, 0x0066C340, 74, [(OBJ, marker({0xAC: fb(3.0)}))] + globals_regions(read, rows=table),
                                       stubs(extra, cond=cond, row=row, in_range=[in_range]), ecx=OBJ, **extra))
    write("0066B5E4_marker_helpers.json", vectors)


def update_vectors(read):
    """0x0066B5F8."""
    vectors = []

    def update(cells=None, widget_flags=0, enable=1, slot=SLOT, widget_present=True, player_bodies=None, **options):
        extra = {}
        bodies = player_bodies or [player_body() for _ in range(4)]
        regions = [(OBJ, marker(cells)), (WIDGET, widget_body(widget_flags)), (EFFECT, fill(0x40, 0x33))]
        for k in range(4):
            regions += player_regions(PLAYERS[k], bodies[k])
        regions += globals_regions(read, slot=slot, enable=enable)
        vectors.append(run(read, 0x0066B5F8, 998, regions, stubs(extra, **options), ecx=OBJ, **extra))

    # states other than 1
    update({0xE4: ("h", 0), 0x1C4: 7})
    update({0xE4: ("h", 0), 0x1C4: 0xFFFFFFFF, 0xD4: 0x1111, 0xD8: 0x2222}, slot=0xFFFF)
    for state in (2, 3, 0x8000, 0x7FFF, 0x4001):
        update({0xE4: ("h", state)})
    for held, widget, effect in ((1, 1, 1), (0, 0, 0), (0, 1, 1), (1, 0, 0)):
        for active in (0, 1):
            update({0xE4: ("h", 0xFFFF), 0xB0: 0x40860000 * held, 0x1C8: WIDGET * widget, 0x1CC: EFFECT * effect}, active=active)
    # state 1, player not in range: the proximity timer
    update(enable=0, in_range=[0])
    update(enable=0, in_range=[0], cells={0x1C4: 0})
    update(connected=0, in_range=[0])
    update(connected=0, in_range=[0], cells={0x1C4: 0})
    for timer, slot_word in ((5, 0x1234), (1, 0xFFFF), (0, 0), (0x80000000, 0x1234), (0x80000001, 0x4321), (0xFFFFFFFF, 0x1234), (2, 0x1234)):
        update({0x1C4: timer, 0x1C: ("h", slot_word)}, in_range=[0], distances=[1.0, 1.0, 1.0, 1.0])
    update({0x1C4: 9}, in_range=[0], players=[0, 0, 0, 0])
    update({0x1C4: 9}, in_range=[0], players=[PLAYERS[0], 0, PLAYERS[2], 0], distances=[50.0, 100.0])
    update({0x1C4: 9}, in_range=[0], distances=[99.0, 100.0, 100.0, 100.0])
    update({0x1C4: 9}, in_range=[0], distances=[100.0, 100.0, 100.0, 100.0])
    update({0x1C4: 9}, in_range=[0], distances=[100.0, 100.0, 100.0, 100.001])
    update({0x1C4: 9}, in_range=[0], distances=[100.0, NaN, 100.0, 100.0])
    update({0x1C4: 9}, in_range=[0], distances=[0x7F800000, 100.0, 100.0, 100.0])
    update({0x1C4: 9}, in_range=[0], distances=[-5.0, -5.0, 0.0, 1.0e30])
    update({0x1C4: 9, 0xAC: NaN}, in_range=[0], distances=[1.0])
    update({0x1C4: 9, 0xAC: fb(-10.0)}, in_range=[0], distances=[100.0])
    update({0x1C4: 9, 0xAC: fb(0.0)}, in_range=[0], distances=[0.0, 0.0, 0.0, 0.0])
    bodies = [player_body(tag=TAG), player_body(tag=TAG ^ 1), player_body(), player_body(tag=0)]
    update({0x1C4: 9}, in_range=[0], player_bodies=bodies, distances=[1.0])
    bodies = [player_body(), player_body(), player_body(tag=TAG ^ 0x80000000), player_body()]
    update({0x1C4: 9}, in_range=[0], player_bodies=bodies, distances=[1.0])
    update({0x1C4: 0x80000001}, in_range=[0], player_bodies=bodies, distances=[1.0])
    # state 1, player in range: effect, widget, entries
    for list_mode in (0, 1):
        for cond in (0, 1):
            for effect_present in (0, 1):
                for effect_ret in (EFFECT, 0):
                    if effect_present and effect_ret == 0:
                        continue
                    cells = {0xE2: ("h", list_mode), 0x1CC: EFFECT * effect_present, 0x1C8: WIDGET}
                    update(cells, enable=0, in_range=[1], cond=cond, effect=effect_ret)
    for list_mode in (2, 3, 0xFFFF, 0x8000, 0x100):
        update({0xE2: ("h", list_mode), 0x1C8: WIDGET}, enable=0, in_range=[1])
    update({0x1C8: WIDGET}, in_range=[1], enable=1, connected=0, slot=0x7FFF)
    update({0x1C8: WIDGET, 0x1D4: 1}, in_range=[1], enable=1, connected=1)
    update({0x1C8: WIDGET, 0x1D4: 0}, in_range=[0, 1], enable=1)
    update({0x1C8: WIDGET, 0x1D4: 0x80000000}, in_range=[1], enable=0)
    # widget entries of an existing widget
    for count in (0, 1, 2, 4, 0xFFFFFFFF, 0x80000000):
        for list_mode in (0, 1):
            update({0x1C8: WIDGET, 0x1B8: count, 0xE2: ("h", list_mode)}, enable=0, in_range=[1], players=[PLAYERS[0], 0, PLAYERS[2], PLAYERS[3]])
    update({0x1C8: WIDGET, 0x1B8: 4, 0xE2: ("h", 1), 0x1A8: 0, 0x1AC: 5, 0x1B0: 0, 0x1B4: 0xFFFFFFFF}, enable=0, in_range=[1],
           player_bodies=[player_body(1), player_body(0), player_body(0xFFFFFFFE), player_body(3)])
    update({0x1C8: WIDGET, 0x1B8: 4, 0xE2: ("h", 1)}, enable=0, in_range=[1], player_bodies=[player_body(1), player_body(0), player_body(0x100), player_body(0x80000001)])
    # widget creation
    for count in (0, 1, 3, 4, 0xFFFFFFFF):
        for widget_ret in (WIDGET, 0):
            update({0x1C8: 0, 0x1B8: count}, enable=0, in_range=[1], widget=widget_ret, widget_flags=0x0001)
    update({0x1C8: 0, 0x1B8: 4, 0xE2: ("h", 1)}, enable=0, in_range=[1], widget_flags=0xFFFF, player_bodies=[player_body(1), player_body(0), player_body(1), player_body(0)])
    update({0x1C8: 0, 0x1B8: 2}, enable=1, in_range=[1], widget_flags=0x0040, cond=1)
    update({0x1C8: 0, 0x1B8: 2, 0xE2: ("h", 1)}, enable=1, in_range=[1], widget_flags=0x0080, effect=0, slot=0xABCD0004)
    write("0066B5F8_marker_update.json", vectors)


def draw_vectors(read):
    """0x0066C38C."""
    vectors = []

    def draw(cells=None, distances=(1.0,), gate=1, reference=None, **options):
        extra = {}
        regions = [(OBJ, marker(cells)), image(read, 0xB35440, 0x80)] + globals_regions(read)
        vectors.append(run(read, 0x0066C38C, 203, regions, stubs(extra, distances=list(distances), gate=gate, **options), ecx=OBJ, **extra))

    for gate in (0, 1, 0xFFFF0000):
        for model in (0, 0x40600000):
            draw({0xC0: 0, 0xD4: model}, gate=gate)
    draw({0xC0: 7, 0xD4: 0x40600000, 0x60: 0xFFFFC000, 0xC8: 0x99, 0xD8: 0xABCD})
    draw({0xC0: 0x10E, 0xD4: 0x40600000})
    draw({0xC0: 0xFFFFFFFF})
    for distance in (0.0, 160000.0, 159999.0, 160001.0, 1.0e30, -1.0, NaN, 0x7F800000, 0xFF800000, 0x80000000):
        for model in (0, 0x40600000):
            draw({0xC0: 0xE, 0xD4: model}, distances=[distance])
    write("0066C38C_marker_draw.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    helper_vectors(read)
    update_vectors(read)
    draw_vectors(read)
