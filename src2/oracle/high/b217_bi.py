"""Batch 217, tag bi: 0x00656460..0x006572EC, the jungle shrimp and seabed dolphin objects.

The two shrimp swim yaw samplers (0x00656460/0x00656644), the shrimp and dolphin archive loaders (0x006565A8/0x00656788), the dolphin's deleting
destructor and destructor (vtable 0x00B32168), its four frame steppers, the draws (0x00656A50..0x00656D18), the update (0x00656E28), the state
machine (0x00656EB4) and the visibility draw (0x006571F4).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
VT = 0x40210000
SLOT = 0x40F00000
RECORD = 0x40300000
ANIM = 0x40300100
MOTION_A = 0x40300200
MOTION_B = 0x40300300
TREE = 0x40310000
SWIM_TREE = 0x40310100
COLORED = 0x40310200
FIRST_TAG = 0x40310300
SECOND_TAG = 0x40310400
TEXTURES = 0x40320000
CAMERA = 0x40500000
PLAYERS = 0x40400000
GLOBALS = 0xA8F724
GLOBALS_SIZE = 0x4C
STEP_TABLE = 0x9C7AC0
FLAGS_ADDRESS = 0xAF034C


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword or ("h", word) or ("b", byte)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            if value[0] == "h":
                struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
            else:
                data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size, cells=None):
    """A region holding the image bytes at the real address; cells maps an address to a dword override."""
    data = bytearray(read(address, size))
    for cell, value in (cells or {}).items():
        struct.pack_into("<I", data, cell - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def globals_region(cells=None):
    """The 0xA8F724..0xA8F770 block of the shrimp, dolphin and model globals; cells maps an address to a dword."""
    return (GLOBALS, blob(GLOBALS_SIZE, {a - GLOBALS: v for a, v in (cells or {}).items()}, 0x5A))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), registers=None, **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    values = dict(FPU)
    values.update(registers or {})
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=values, **extra)


class EdxPoseStub(Stub):
    """A stub for 0x0082FACC that also writes a fixed three-dword pose to the point at edx."""

    def __init__(self, ident, pose, **kw):
        super().__init__(ident, **kw)
        self.pose = pose

    def code(self, page):
        """Splice the pose store in before the return-value fetch."""
        base = super().code(page)
        at = base.index(b"\x8b\x15" + struct.pack("<I", page + 0x3C0))
        extra = b"\xc7\x02" + dword(self.pose[0]) + b"\xc7\x42\x04" + dword(self.pose[1]) + b"\xc7\x42\x08" + dword(self.pose[2])
        return (base[:at] + extra + base[at:0x380])[:0x380] + base[0x380:]


def floats(*values):
    """The bits of the given floats."""
    return [fbits(v) for v in values]


# 0x00656460 / 0x00656644: the shrimp swim yaw samplers.

def track_vectors(read):
    """The clamp both ways, the table row, the pose and target, and the truncated yaw."""
    vectors = []
    cases = [(5, 0.0, 0, (1.0, 2.0, 3.0), (4.0, 2.0, 7.0), 1), (200, 100.0, 1, (0.0, 0.0, 0.0), (5.0, 0.0, 0.0), 0),
             (5, 100.0, 2, (1.0, 0.0, -1.0), (-3.0, 0.0, -4.0), 7), (0, 100.0, 0, (2.0, 2.0, 2.0), (2.0, 2.0, 2.0), 1),
             (0x80000001, 100.0, 1, (0.5, 0.5, 0.5), (0.5, 0.5, -2.5), 0xFFFFFFFF), (1, 0.0, 3, (-1.5, 0.25, 8.0), (9.0, 3.0, -7.5), 3),
             (50, 25.0, 0, (-1.5, 0.25, 8.0), (-9.0, 3.0, 7.5), 2), (0xFFFFFFFF, 50.0, 1, (100.0, 1.0, 100.0), (-100.0, 1.0, -100.0), 5),
             (30, 1000.0, 2, (0.0, 0.0, 0.0), (0.0, 0.0, 6.5), 0), (30, 1000.0, 0, (0.0, 0.0, 0.0), (-0.001, 0.0, 6.5), 0)]
    for entry, size, limit_global, adjust, rows, stride in ((0x00656460, 327, 0x937550, 0x937380, 0x93732C, 24),
                                                           (0x00656644, 323, 0x93754C, 0x937368, 0x9372AC, 20)):
        for k, (count, limit, index, first, target, ret) in enumerate(cases):
            extra = {"pose": floats(*first), "target": floats(*target)}
            regions = [(OBJ, blob(0x400, {0x98: ANIM, 0xA0: RECORD, 0xC8: index, 0xAC: 0x11111111, 0xB0: 0x22222222, 0xB4: 0x33333333,
                                         0xB8: 0x44444444, 0xBC: 0x55555555, 0xC0: 0x66666666, 0xC4: 0x77777777})),
                       (RECORD, blob(0x10, {4: count})), image(read, 0x9372AC, 0x2A8, {limit_global: fbits(limit)})]
            stubs = [Stub(0x008304C8, regs=("ecx",), args=1, pop=4),
                     EdxPoseStub(0x0082FACC, floats(*first), regs=("ecx",), args=3, pop=12),
                     returns(extra, 0x00653FC4, [ret], regs=("ecx",), args=4, pop=0x10, fills=[(3, b"".join(dword(v) for v in floats(*target)))]),
                     Stub(0x0082F9C4, deref=[("ecx", 12), ("edx", 12)]), Stub(0x007A8D98, args=3, deref=[(0, 12)])]
            vectors.append(run(read, entry, size, regions, stubs, ecx=OBJ, **extra))
    write("00656460_ebi_dolphin_swim_yaw.json", vectors)


# 0x006565A8 / 0x00656788: the archive loaders.

def load_vectors(read):
    """Both loaders with a working and a failed allocation; the dolphin loader's record words and the null archive read."""
    vectors = []
    ARCH = 0x40600000
    for k, alloc in enumerate([ARCH, 0, ARCH + 0x1000]):
        extra = {}
        regions = [(GLOBALS, blob(0x10, {}, 0x5A)), image(read, 0x9C7A18, 0x20), image(read, 0x9378E0, 0x20)]
        stubs = [returns(extra, 0x008581C5, [alloc], args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                 returns(extra, 0x008009DC, [0x40700000 + k], args=1)]
        vectors.append(run(read, 0x006565A8, 154, regions, stubs, **extra))
    for k, (alloc, cells) in enumerate([(ARCH, {}), (0, {}), (ARCH + 0x1000, {0x93727C: 0xAABBCCDD, 0x937280: 0x2222_1111, 0x937284: 0xFFFF_8000}),
                                         (ARCH + 0x2000, {0x93727C: 0, 0x937280: 0, 0x937284: 0})]):
        extra = {}
        regions = [(GLOBALS, blob(0x10, {}, 0x5A)), image(read, 0x9C79EC, 0x20), image(read, 0x9378C8, 0x20), image(read, 0x93727C, 0x10, cells)]
        regions.append((alloc, blob(0x440, {0x430: 0x13579BDF + k})) if alloc else (0, blob(0x1000, {0x430: 0x01020304})))
        stubs = [returns(extra, 0x008581C5, [alloc], args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                 returns(extra, 0x008009DC, [0x40700000 + k], args=1), returns(extra, 0x005B8610, [0x40710000 + k], regs=("ecx",), args=1, pop=4),
                 Stub(0x00608470, args=6, deref=[(5, 14)])]
        vectors.append(run(read, 0x00656788, 264, regions, stubs, **extra))
    write("006565A8_ebi_dolphin_load.json", vectors)


# 0x00656890 / 0x006568B4: the destructors.

def destroy_vectors(read):
    """The destructor and the deleting destructor with every low flag pattern."""
    vectors = []
    stubs = lambda: [Stub(0x005C2F74, args=1), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x007B4AEC, regs=("ecx",))]
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        vectors.append(run(read, 0x00656890, 33, [(OBJ, blob(0x100, {0: 0x11223344}))], stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x006568B4, 102, [(OBJ, blob(0x100, {0: 0x11223344}))], stubs(), ecx=OBJ))
    write("00656890_ebi_dolphin_destroy.json", vectors)


# 0x0065691C / 0x00656990 / 0x006569C0 / 0x00656A2C: the steppers.

def motion_region(address, count):
    """A motion record whose +4 holds the length."""
    return (address, blob(0x10, {4: count}))


def step_vectors(read):
    """The frame wrap both ways, the phase, the alpha cap and floor, the sine results."""
    vectors = []
    for frame, count, phase, sine, alpha in [(0.0, 100, 0, 0.5, 0.25), (98.0, 100, 0xFFFFFE00, -1.0, 0.0), (97.9999, 100, 0x12345, 1.0, -3.0),
                                              (1.0, 0, 0x300, 0.3, 0.5), (1.0, 0x80000000, 7, -0.7, 100.0), (1.0, 0x80000001, 0xFFFFFFFF, 0.0, 0.0)]:
        extra = {}
        regions = [(OBJ, blob(0x400, {0xB8: fbits(frame), 0xC8: phase, 0xC4: fbits(alpha), 0xB4: 0x77777777})),
                   globals_region({0xA8F764: MOTION_B}), motion_region(MOTION_B, count), image(read, 0x937920, 0x80)]
        vectors.append(run(read, 0x0065691C, 115, regions, [returns(extra, 0x0082DCBC, floats(sine), regs=("ecx",), st0=True)], ecx=OBJ, **extra))
    for phase, sine in [(0, 0.5), (0xFFFFFE00, -1.0), (0x12345, 0.75), (0x7FFFFF00, 0.0)]:
        extra = {}
        regions = [(OBJ, blob(0x400, {0xC8: phase, 0xC4: 0x77777777}))] + [image(read, 0x937920, 0x80)]
        vectors.append(run(read, 0x00656990, 46, regions, [returns(extra, 0x0082DCBC, floats(sine), regs=("ecx",), st0=True)], ecx=OBJ, **extra))
    for frame, count, alpha in [(0.0, 100, 0.0), (98.0, 100, 0.45), (97.0, 100, 0.5), (0.0, 0, -1.0), (1.0, 100, 100.0), (50.5, 0x80000000, 0.46),
                                (3.0, 100, 0x7FC00000), (3.0, 0xFFFFFFFF, 0.449)]:
        value = alpha if isinstance(alpha, int) else fbits(alpha)
        regions = [(OBJ, blob(0x400, {0xB4: fbits(frame), 0xC4: value})), globals_region({0xA8F760: MOTION_A}), motion_region(MOTION_A, count),
                   image(read, 0x937920, 0x80)]
        vectors.append(run(read, 0x006569C0, 105, regions, [], ecx=OBJ))
    for alpha in [0.0, 0.04, 0.05, 0.06, -3.0, 100.0, 0x7FC00000, 0x80000000, 0x3D4CCCCD]:
        value = alpha if isinstance(alpha, int) else fbits(alpha)
        vectors.append(run(read, 0x00656A2C, 36, [(OBJ, blob(0x400, {0xC4: value})), image(read, 0x937920, 0x80)], [], ecx=OBJ))
    write("0065691C_ebi_dolphin_steps.json", vectors)


# 0x00656A50..0x00656D18: the draws.

def draw_stubs():
    """The callees of the draws."""
    return [Stub(0x00835068), Stub(0x00835078), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082DBAC), Stub(0x0082DAB0),
            Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x00835090, regs=("ecx",)), Stub(0x00835574, regs=("ecx", "edx"), args=1, pop=4), Stub(0x0082D710, args=1, deref=[(0, 16)]),
            Stub(0x0081A588, args=2), Stub(0x00831758, regs=("ecx",))]


def model_globals(**cells):
    """The model globals pointing at the model records."""
    values = {0xA8F744: 0, 0xA8F74C: TREE, 0xA8F750: SWIM_TREE, 0xA8F754: COLORED, 0xA8F758: FIRST_TAG, 0xA8F75C: SECOND_TAG, 0xA8F760: MOTION_A,
              0xA8F764: MOTION_B, 0xA8F768: TEXTURES}
    values.update({int(k, 16): v for k, v in cells.items()})
    return globals_region(values)


def draw_vectors(read):
    """All four draws with several color rows, and the counter dispatch."""
    vectors = []
    for entry, size in ((0x00656A68, 282), (0x00656B84, 259), (0x00656C88, 142), (0x00656D18, 271)):
        for k, (color, alpha, flags, angle, frame_a, frame_b) in enumerate([(0, 0.25, 0x1234, 0x4000, 3.0, 4.5), (1, 0.5, 0, 0xFFFF, 0.0, 0.0),
                                                                          (2, 0.0, 0xFFFFFFFF, 0x8001, 1.5, 7.25), (3, 1.0, 0x10, 0, 2.0, 2.0),
                                                                          (2, 0.1, 5, 0, 0, 0)]):
            regions = [(OBJ, blob(0x400, {0x38: fbits(1.5), 0x3C: fbits(-2.0), 0x40: fbits(3.25), 0x60: angle, 0xB4: fbits(frame_a), 0xB8: fbits(frame_b),
                                         0xC4: fbits(alpha), 0xD0: color})),
                       model_globals(), (FLAGS_ADDRESS, dword(flags)), (0xAAB518, dword(0xCAFEBABE)), (COLORED, blob(0x10, {4: 0x41100000 + k})),
                       (FIRST_TAG, blob(0x10, {4: 0x41200000})), (SECOND_TAG, blob(0x10, {4: 0x41300000})), image(read, STEP_TABLE, 0xC8)]
            vectors.append(run(read, entry, size, regions, draw_stubs(), ecx=OBJ))
    for counter in (0x3B, 0x3C, 0x3D, 0, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        regions = [(OBJ, blob(0x400, {0x38: fbits(1.5), 0xC0: counter, 0xD0: 1, 0xC4: fbits(0.5)})), model_globals(), (COLORED, blob(0x10, {4: 0x41100000})),
                   (FIRST_TAG, blob(0x10, {4: 0x41200000})), (SECOND_TAG, blob(0x10, {4: 0x41300000})), (FLAGS_ADDRESS, dword(0x1234)),
                   (0xAAB518, dword(0)), image(read, STEP_TABLE, 0xC8)]
        vectors.append(run(read, 0x00656A50, 23, regions, draw_stubs(), ecx=OBJ))
    write("00656A50_ebi_dolphin_draws.json", vectors)


# 0x00656E28 / 0x00656EB4 / 0x006571F4: the update, the state machine and the visibility draw.

def machine_stubs(extra, players=(), distances=(), switch=(0,), mode=(1,), squared=(0.0,), projected=0.0, virtual=(1,), sine=0.5):
    """Every callee of the update family; the result lists are recorded in the vector."""
    extra["projected"] = fbits(projected)
    return [returns(extra, 0x008144B0, [0], args=5, deref=[(2, 12)]), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8),
            Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), returns(extra, 0x0068D5A8, list(players) or [0], args=1),
            returns(extra, 0x00836208, floats(*distances) if distances else [0], args=2, deref=[(0, 12), (1, 12)], st0=True),
            returns(extra, 0x004D31F4, list(mode), args=1), Stub(0x004D3250), Stub(0x004D33C0, args=2, deref=[(0, 12), (1, 12)]),
            returns(extra, 0x00816EEC, list(switch), args=1),
            returns(extra, 0x0078EA2C, floats(*squared), args=2, deref=[(0, 12), (1, 12)], st0=True),
            Stub(0x0082F09C, regs=("ecx", "edx"), args=1, pop=4, fills=[(0, dword(fbits(projected)))]),
            Stub(0x008056B0, args=5), returns(extra, SLOT, list(virtual), regs=("ecx",), args=2, pop=8), Stub(0x0061CDB0, regs=("ecx",)),
            returns(extra, 0x0082DCBC, floats(sine), regs=("ecx",), st0=True)] + draw_stubs()


def machine_regions(read, cells, players=(), globals_cells=None):
    """The object, its vtable, the model records, the player slots, the camera and the constants."""
    regions = [(OBJ, blob(0x400, cells)), (VT, blob(0x100, {0x24: SLOT}, 0)), model_globals(**(globals_cells or {})), (FLAGS_ADDRESS, dword(0x1234)),
               (0xAAB518, dword(0xCAFEBABE)), image(read, STEP_TABLE, 0xC8), image(read, 0x937920, 0x80), (0xAAFCA0, dword(0x77)),
               (COLORED, blob(0x10, {4: 0x41100000})), (FIRST_TAG, blob(0x10, {4: 0x41200000})), (SECOND_TAG, blob(0x10, {4: 0x41300000})),
               motion_region(MOTION_A, 100), motion_region(MOTION_B, 100), (CAMERA, blob(0x200, {0x178: fbits(1.0), 0x17C: fbits(2.0), 0x180: fbits(3.0)})),
               (0xA48A4C, struct.pack("<hhII", 300, 0, 0, CAMERA)), (0x9ACB68, struct.pack("<hh", 20, 0))]
    for k, owner in enumerate(players):
        if owner is not None:
            regions.append((PLAYERS + 0x1000 * k, blob(0x400, {0x3F0: owner, 0x38: fbits(5.0 + k), 0x3C: fbits(1.0), 0x40: fbits(-2.0)})))
    return regions


def player_addresses(owners):
    """The slot results for the given per-slot owner ids (None: an empty slot)."""
    return [0 if owner is None else PLAYERS + 0x1000 * k for k, owner in enumerate(owners)]


def machine_vectors(read):
    """The state machine in every state with its guards, the update and the visibility draw."""
    vectors = []
    base = {0: VT, 0x38: fbits(1.5), 0x3C: fbits(-2.0), 0x40: fbits(3.25), 0x60: 0x4321, 0x68: fbits(7.0), 0x6C: fbits(8.0), 0x70: fbits(9.0), 0xCC: 5,
            0xC4: fbits(0.5), 0xD0: 1, 0xB4: fbits(2.0), 0xB8: fbits(3.0), 0xC8: 0x100, 0xC0: 9, 0xBC: ("b", 0)}
    near, far = 0x77, 0x99
    # 0x00656EB4 direct: states 0..5 and out of range.
    for state, mode, switch, forced in [(0, 0, 1, 0), (0, 1, 1, 0), (0, 0xFF, 0x101, 0), (0, 0, 0, 0), (0, 0, 2, 0), (0, 0, 1, 1), (0, 1, 1, 1)]:
        extra = {}
        cells = {**base, **{0xAC: state, 0xBC: ("b", mode)}}
        vectors.append(run(read, 0x00656EB4, 832, machine_regions(read, cells, globals_cells={"A8F744": forced}),
                           machine_stubs(extra, switch=[switch]), ecx=OBJ, **extra))
    for mode, counter, request, frame in [(0, 0x3C, 1, 0.0), (0, 0x3D, 1, 0.0), (0, 0x3D, 1, 98.5), (0, 0, 1, 1.0), (0, 0x80000000, 1, 1.0), (1, 0x3D, 0, 1.0),
                                          (1, 0x3D, 1, 1.0), (1, 0x20, 1, 1.0), (2, 1, 1, 1.0), (2, 2, 1, 1.0), (2, 0x3E, 1, 5.0), (2, 0x3D, 1, 5.0),
                                          (2, 0, 1, 5.0), (3, 0x50, 1, 99.0)]:
        extra = {}
        cells = {**base, **{0xAC: 1, 0xBC: ("b", mode), 0xC0: counter, 0xB8: fbits(frame)}}
        vectors.append(run(read, 0x00656EB4, 832, machine_regions(read, cells), machine_stubs(extra, mode=[request]), ecx=OBJ, **extra))
    watch_cases = [([None] * 12, [], 2), ([None, near, None] + [None] * 9, [20.0], 2), ([far] * 12, [], 2),
                   ([near] * 3 + [None] * 9, [200.0, 69.9, 5.0], 2), ([None] * 11 + [near], [70.0], 2), ([near] * 12, [70.0] * 12, 2),
                   ([None] * 12, [], 5), ([near] + [None] * 11, [99.9], 5), ([near, near] + [None] * 10, [100.0, 100.0], 5),
                   ([near] * 12, [150.0] * 12, 5), ([None, far, near] + [None] * 9, [0x7FC00000 >> 0], 5)]
    for owners, distances, state in watch_cases:
        extra = {}
        cells = {**base, **{0xAC: state, 0xB4: fbits(2.0)}}
        dist = [d if isinstance(d, float) else struct.unpack("<f", struct.pack("<I", d))[0] for d in distances]
        vectors.append(run(read, 0x00656EB4, 832, machine_regions(read, cells, owners),
                           machine_stubs(extra, players=player_addresses(owners), distances=dist), ecx=OBJ, **extra))
    for state, frame in [(3, 5.0), (3, 1.7999999523162842), (3, 1.0), (3, 1.8), (4, 0.0), (4, 98.0), (4, 99.0), (4, 99.5), (4, 100.0), (6, 1.0),
                         (0xFFFFFFFF, 1.0), (7, 1.0)]:
        extra = {}
        cells = {**base, **{0xAC: state, 0xB4: fbits(frame)}}
        vectors.append(run(read, 0x00656EB4, 832, machine_regions(read, cells), machine_stubs(extra), ecx=OBJ, **extra))
    # 0x00656E28: every state with and without the forced-idle global.
    for state in range(7):
        for forced in (0, 1):
            extra = {}
            cells = {**base, **{0xAC: state, 0xBC: ("b", 2), 0xC0: 0x80, 0xCC: 3}}
            owners = [None] * 12
            vectors.append(run(read, 0x00656E28, 140, machine_regions(read, cells, owners, {"A8F744": forced}),
                               machine_stubs(extra, switch=[1, 0]), ecx=OBJ, **extra))
    # 0x006571F4: forced idle, the virtual guard and the distance bands.
    visibility = [(0, 0, 1, 1.0, 0.0), (0, 0, 1, 70000.0, 0.0), (0, 0, 1, 500000.0, 0.0), (0, 0, 1, 62500.0, -251.0), (0, 0, 1, 62500.0, -250.0),
                  (0, 0, 1, 100000.0, 0.0), (0, 0, 1, 100000.0, 400.0), (0, 0, 1, 100000.0, 570.0), (0, 0, 1, 100000.0, 571.0),
                  (0, 0, 1, 490000.0, 0.0), (0, 0, 1, 490000.5, 0.0), (0, 0, 1, 0x7FC00000, 0.0), (0, 0, 1, 100000.0, 0x7FC00000),
                  (2, 0, 1, 1.0, 0.0), (1, 0, 1, 1.0, 0.0), (1, 0, 0, 1.0, 0.0), (3, 0, 5, 1.0, 0.0), (4, 0, 1, 1.0, 0.0), (5, 0, 1, 1.0, 0.0),
                  (1, 1, 1, 1.0, 0.0), (3, 1, 1, 100000.0, 0.0), (2, 1, 1, 1.0, 0.0)]
    for state, forced, virtual, squared, projected in visibility:
        extra = {}
        sq = squared if isinstance(squared, float) else struct.unpack("<f", struct.pack("<I", squared))[0]
        pr = projected if isinstance(projected, float) else struct.unpack("<f", struct.pack("<I", projected))[0]
        cells = {**base, **{0xAC: state, 0xBC: ("b", 2), 0xC0: 0x80}}
        vectors.append(run(read, 0x006571F4, 245, machine_regions(read, cells, [], {"A8F744": forced}),
                           machine_stubs(extra, squared=[sq], projected=pr, virtual=[virtual]), ecx=OBJ, **extra))
    write("00656EB4_ebi_dolphin_machine.json", [v for v in vectors if v["entry"] == 0x00656EB4])
    write("00656E28_ebi_dolphin_update.json", [v for v in vectors if v["entry"] != 0x00656EB4])


def generate(read):
    """Write every fixture of this batch."""
    track_vectors(read)
    load_vectors(read)
    destroy_vectors(read)
    step_vectors(read)
    draw_vectors(read)
    machine_vectors(read)
