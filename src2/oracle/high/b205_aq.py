"""Batch 205, tag aq: 0x00645364..0x006462D4, the city traffic (vehicle lanes) and the city door objects.

The traffic: vehicle draw (0x00645364), manager constructor and step (0x006454A8, 0x006454FC), lane model release (0x00645478),
the lane setup, accessors, loader and releaser of the archive globals (0x00645884..0x00645B18). The doors: base destructor and the
variant destructors with their deleting forms (0x00645BB4..0x00645E34), the state virtuals (0x00645EB0..0x00645FEC), the
constructors (0x0064607C, 0x006460D8), the draw (0x006461F8) and the two factories in the gaps (0x00646000, 0x00646258).
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

X87_DOUBLE = 0x027F

OBJ = 0x40200000
VTABLE = 0x40210000
TASK = 0x40220000
RECORD = 0x40230000
OBJ2 = 0x40240000
ARCH = 0x40300000
RECS = 0x40310000
MOTS = 0x40320000
MOTION_BASE = 0x40330000
LANE_ARCH = 0x40340000
LANE_RECS = 0x40350000
TEXLIST = 0x40360000
TEXSTRUCT = 0x40370000
LANE_MODELS = 0x40380000
CHILDREN = 0x40400000
NEW_VEHICLES = 0x40500000
POSES = 0x41200000

# Globals (bss: not in the image).
G_LANES = 0xA8F3E0      # 0xA8F3E4..0xA8F434
G_LANES_SIZE = 0x60
G_RATIOS = 0xA8F400
G_PARENT = 0xACA350
G_HANDLES = 0xAAB3F0

# Virtual call targets the harness patches (any address works; the stub logs it as the identity).
SLOT = {off: 0x00700000 + 0x10 * off for off in (0x24, 0x30, 0x34, 0x38, 0x3C, 0x40, 0x44, 0x48, 0x4C, 0x50)}


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def fbits(value):
    """The raw dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def vtable(slots):
    """A vtable region body with the given (offset: function) slots."""
    return blob(0x100, slots, seed=0)


def run(read, entry, size, regions, stubs, **kw):
    """One scenario with the stubs' return values recorded as the vector's rets (hex ident: values)."""
    rets = {f"{s.ident:08X}": s.ret for s in stubs if s.ret != [0]}
    return scenario(read, entry, size, regions, stubs, rets=rets, **kw)


class PoseStub(Stub):
    """A stub for 0x0082FACC that also writes the next three dwords of a pose table to the point at edx."""

    def __init__(self, ident, **kw):
        super().__init__(ident, **kw)

    def code(self, page):
        """Splice the pose copy in before the return-value fetch."""
        base = super().code(page)
        counter = page + 0x3C0
        at = base.index(b"\x8b\x15" + struct.pack("<I", counter))
        extra = b"\xa1" + struct.pack("<I", counter) + b"\x8d\x04\x40"
        for k in (0, 4, 8):
            extra += b"\xff\x34\x85" + struct.pack("<I", POSES + k)
            extra += b"\x8f\x02" if k == 0 else b"\x8f\x42" + bytes([k])
        body = (base[:at] + extra + base[at:0x380])[:0x380]
        return body + base[0x380:]


def pose_table(poses):
    """The unrecorded pose table: three dwords per call."""
    return bytes(b for pose in poses for value in pose for b in struct.pack("<I", value & 0xFFFFFFFF)).ljust(64 * 12, b"\0")


def lanes_region(archive=ARCH, lane_archive=LANE_ARCH, textures=TEXLIST, models=None, tex=0x40910000, extra=None):
    """The 0xA8F3E0 globals block: lane archive, lane textures, five lane models, texture list and archive."""
    cells = {0x04: lane_archive, 0x08: textures, 0x50: tex, 0x54: archive}
    for k in range(5):
        cells[0x0C + 4 * k] = (models or [LANE_MODELS + 0x100 * k for k in range(5)])[k]
    cells.update(extra or {})
    return (G_LANES, blob(G_LANES_SIZE, cells, seed=0))


def archive_regions(count=0x30):
    """The archive of the vehicle models: model records at +0x42C (16-byte stride, model at +8) and motions at +0x430."""
    recs = bytearray()
    for i in range(count):
        recs += struct.pack("<4I", 0xAAAA0000 + i, 0xBBBB0000 + i, 0x40A00000 + 0x40 * i, 0xCCCC0000 + i)
    mots = bytearray()
    for i in range(24):
        mots += struct.pack("<2I", 0xDDDD0000 + i, MOTION_BASE + 0x40 * i)
    return [(ARCH, blob(0x440, {0x42C: RECS, 0x430: MOTS})), (RECS, bytes(recs)), (MOTS, bytes(mots))]


def lane_archive_regions():
    """The lane archive, with model records of the same layout."""
    recs = bytearray()
    for i in range(8):
        recs += struct.pack("<4I", 0xEEEE0000 + i, 0xFFFF0000 + i, 0x40B00000 + 0x40 * i, 0x11110000 + i)
    return [(LANE_ARCH, blob(0x440, {0x42C: LANE_RECS})), (LANE_RECS, bytes(recs))]


def generate(read):
    """Write the fixtures."""
    write("00645364_city_traffic_draw.json", draw_vectors(read))
    write("00645478_city_traffic_manager.json", manager_vectors(read))
    write("006454FC_city_traffic_update.json", update_vectors(read))
    write("00645884_city_traffic_resources.json", resource_vectors(read))
    write("00645BB4_city_door_destroy.json", destroy_vectors(read))
    write("00645EB0_city_door_states.json", state_vectors(read))
    write("0064607C_city_door_construct.json", construct_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# The vehicle draw.

def draw_vectors(read):
    """The vehicle draw: the view check, the per-type models and the lane model with the texture switch."""
    vectors = []
    tables = image(read, 0x935578, 0x74)

    def stubs(view):
        return [Stub(SLOT[0x24], regs=("ecx",), args=2, pop=8, ret=[view]), Stub(0x82DAB0), Stub(0x82D7B0),
                Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
                Stub(0x830C04, regs=("ecx", "edx")), Stub(0x829CC8, regs=("ecx",)), Stub(0x82E1E8, args=1),
                Stub(0x82DBAC), Stub(0x831758, regs=("ecx",)), Stub(0x52DDAC, regs=("ecx",), args=2, pop=8), Stub(0x82DA80)]

    def vector(view, kind, counter, word, lane_archive=LANE_ARCH, textures=TEXSTRUCT):
        obj = blob(0x100, {0: VTABLE, 0x38: fbits(1.5), 0x3C: fbits(-2.5), 0x40: fbits(7.0), 0x60: 0x1234, 0x64: 0x5678,
                           0x9C: kind, 0xA0: word, 0xA4: counter})
        regions = ([(OBJ, obj), (VTABLE, vtable({0x24: SLOT[0x24]})), tables, lanes_region(lane_archive=lane_archive, textures=textures),
                    (TEXSTRUCT, blob(0x10, {0: TEXLIST + 0x100})), (TEXLIST + 0x100, blob(0x40, {8: 0x11112222, 0x20: 0x33334444}))]
                   + archive_regions() + lane_archive_regions())
        return run(read, 0x645364, 274, regions, stubs(view), ecx=OBJ)

    vectors.append(vector(0, 2, 0x20, 5))
    vectors.append(vector(0xFFFFFFFF, 0, 0x01, 5))
    for kind in range(5):
        for counter, word in ((0, 5), (0x13, 0x8001), (0x14, 0x7FFF), (0xFFFFFFFF, 0xFFFF)):
            vectors.append(vector(1, kind, counter, word))
    vectors.append(vector(1, 0, 0x30, 9, lane_archive=0))
    vectors.append(vector(2, 3, 0x14, 9, lane_archive=0))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The manager: constructor, lane model release.

def manager_vectors(read):
    """The manager constructor and the lane model release."""
    vectors = []
    for parent in (0x5A5A1234, 0):
        stubs = [Stub(0x8193CC, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(read, 0x6454A8, 82, [(OBJ, blob(0x100)), image(read, 0x9C7024, 8)], stubs, ecx=OBJ, stack=[parent]))
    for present in (0b00000, 0b11111, 0b10101, 0b01010, 0b00001, 0b10000, 0b01100):
        models = [(LANE_MODELS + 0x100 * k) if present >> k & 1 else 0 for k in range(5)]
        regions = [lanes_region(models=models)]
        vectors.append(run(read, 0x645478, 46, regions, [Stub(0x44BBAC, regs=("ecx",), args=1, pop=4)]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The manager step.

def lane_record(timer, count, children):
    """The 16-byte lane record: timer, count and up to two vehicle pointers."""
    return [timer, count] + (list(children) + [0, 0])[:2]


def update_vectors(read):
    """The manager step: pruning, timer countdown and spawns."""
    vectors = []

    def child(lane, k, near=0.0, speed=0.0):
        return CHILDREN + 0x1000 * lane + 0x100 * k

    def vector(lanes, rands, lives, allocs, counter=0x14, ratios=None, lengths=None, ready=()):
        """lanes: per lane (timer, count, children); the children are created in a block per (lane, k)."""
        cells = {0x24: counter}
        regions = [(OBJ, blob(0x100, cells)), image(read, 0x9C7028, 4)]
        obj = bytearray(blob(0x100, cells))
        for g, (timer, count, children) in enumerate(lanes):
            for i, value in enumerate(lane_record(timer, count, children)):
                struct.pack_into("<I", obj, 0x28 + 16 * g + 4 * i, value)
        regions[0] = (OBJ, bytes(obj))
        for g in range(5):
            for k in range(2):
                near, speed = (ready[g][k] if ready and ready[g] and len(ready[g]) > k else (0.0, 0.0))
                regions.append((CHILDREN + 0x1000 * g + 0x100 * k, blob(0x98, {0x90: fbits(near), 0x94: fbits(speed)})))
        ratio = ratios or [0.5, 0.75, 1.0, 1.25, 1.5]
        length = lengths or [10.0, 20.0, 30.0, 40.0, 50.0]
        regions.append((G_RATIOS, struct.pack("<5f", *ratio) + struct.pack("<5f", *length)))
        regions.append((NEW_VEHICLES, blob(0x380)))
        stubs = [Stub(0x8173B4, regs=("ecx",), ret=lives), Stub(0x8587A5, ret=rands), Stub(0x5CABA4, args=1, ret=allocs),
                 Stub(0x7BA278, regs=("ecx",), args=1, pop=4), Stub(0x644F58, regs=("ecx",))]
        return run(read, 0x6454FC, 902, regions, stubs, ecx=OBJ, registers={"fpcw": X87_DOUBLE})

    def kids(lane, count):
        return [child(lane, k) for k in range(count)]

    new = [NEW_VEHICLES + 0xB0 * n for n in range(5)]
    idle = [(50, 2, kids(g, 2)) for g in range(5)]
    # Nothing spawns: both vehicles live, or the timers just count down.
    vectors.append(vector(idle, [0], [1] * 16, new))
    vectors.append(vector([(50, 0, []), (3, 1, kids(1, 1)), (2, 1, kids(2, 1)), (100, 0, []), (9, 1, kids(4, 1))], [0], [1] * 16, new))
    # Pruning: dead and missing vehicles, front, back and both.
    vectors.append(vector([(50, 2, kids(0, 2)), (50, 2, kids(1, 2)), (50, 2, kids(2, 2)), (50, 2, kids(3, 2)), (50, 1, kids(4, 1))],
                          [0], [0, 1, 1, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1], new))
    vectors.append(vector([(50, 2, [0, child(0, 1)]), (50, 2, [child(1, 0), 0]), (50, 2, [0, 0]), (50, 1, [0]), (50, 0, [])],
                          [0], [1] * 16, new))
    # Spawns on each lane: types, speeds, the lane 1/2 counter and the allocation failure.
    for lane in range(5):
        for rands in ([0, 0, 0], [16384, 16384, 16384], [32767, 32767, 32767], [5000, 30000, 12345], [26214, 26214, 8192]):
            lanes = [(50, 2, kids(g, 2)) for g in range(5)]
            lanes[lane] = (1, 0, [])
            vectors.append(vector(lanes, rands, [1] * 16, new))
    for counter in (0x14, 0x26, 0x27, 0x28, 0x29, 0xFFFFFFFF):
        for lane in (1, 2):
            lanes = [(50, 2, kids(g, 2)) for g in range(5)]
            lanes[lane] = (0, 0, [])
            vectors.append(vector(lanes, [100, 32767, 100], [1] * 16, new, counter=counter))
            vectors.append(vector(lanes, [100, 26000, 100], [1] * 16, new, counter=counter))
    lanes = [(1, 0, []), (1, 0, []), (1, 0, []), (1, 0, []), (1, 0, [])]
    vectors.append(vector(lanes, [100, 20000, 7000, 3000, 16000, 12000, 32767, 600, 25000, 9000, 0, 31000, 4000, 22000, 15000], [1] * 16, new))
    vectors.append(vector(lanes, [100, 20000, 7000, 3000, 16000], [1] * 16, [0, 0, new[0], 0, new[1]]))
    # A spawn behind a vehicle: the speed is copied when the lane length times a half exceeds the vehicle's progress.
    for near, speed in ((0.0, 3.5), (4.0, 3.5), (5.0, 7.0), (6.0, 7.0), (-1.0, 9.0)):
        lanes = [(1, 1, kids(0, 1)), (1, 1, kids(1, 1)), (1, 1, kids(2, 1)), (50, 1, kids(3, 1)), (50, 1, kids(4, 1))]
        ready = [[(near, speed)] for _ in range(5)]
        vectors.append(vector(lanes, [100, 20000, 7000, 3000, 16000, 12000, 32767, 600, 25000], [1] * 16, new, ready=ready))
    # A spawn in a lane that lost a vehicle on the same step.
    lanes = [(1, 2, kids(0, 2)), (1, 2, kids(1, 2)), (1, 2, kids(2, 2)), (50, 1, kids(3, 1)), (50, 1, kids(4, 1))]
    vectors.append(vector(lanes, [100, 20000, 7000, 3000, 16000, 12000, 32767], [0, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1], new,
                          ready=[[(1.0, 2.0), (3.0, 4.0)]] * 5))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The resources: accessors, loader, releaser, lane setup.

def resource_vectors(read):
    """The accessors, the loader, the releaser and the lane setup."""
    vectors = []
    glob = (G_LANES, blob(G_LANES_SIZE, {0x54: ARCH, 0x50: 0x40910000}, seed=0))
    for entry, size in ((0x645AE8, 24), (0x645B00, 21)):
        for index in (0, 1, 4, 0xF, 0x13, 0x17):
            vectors.append(run(read, entry, size, [glob] + archive_regions(), [], stack=[index]))

    for allocation in (0, 0x40920000):
        stubs = [Stub(0x8581C5, args=1, ret=[allocation]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
                 Stub(0x8009DC, args=1, ret=[0x40930000])]
        regions = [(G_LANES, blob(G_LANES_SIZE, {0x50: 0x11111111, 0x54: 0x22222222})), image(read, 0x9C70D4, 0x20),
                   image(read, 0x935954, 0x20)]
        vectors.append(run(read, 0x645B18, 154, regions, stubs))

    for textures in (0, 0x40930000):
        for archive in (0, 0x40920000):
            stubs = [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
            vectors.append(run(read, 0x645AA4, 65, [(G_LANES, blob(G_LANES_SIZE, {0x50: textures, 0x54: archive}))], stubs))

    vectors += setup_vectors(read)
    return vectors


def setup_vectors(read):
    """The lane setup 0x00645884."""
    vectors = []

    def vector(frames, lengths, poses, archive, textures=0x40940000, allocs=(0x40950000,), counts=None):
        regions = ([(G_LANES, blob(G_LANES_SIZE, {0x04: 0xA5A5A5A5, 0x08: 0xA5A5A5A5, 0x0C: 0xA5A5A5A5, 0x10: 0xA5A5A5A5,
                                                   0x14: 0xA5A5A5A5, 0x18: 0xA5A5A5A5, 0x1C: 0xA5A5A5A5, 0x20: 0xA5A5A5A5,
                                                   0x54: ARCH}, seed=0)),
                    image(read, 0x935578, 0x74)])
        arch = archive_regions()
        mots = bytearray()
        for i in range(24):
            mots += struct.pack("<2I", 0xDDDD0000 + i, MOTION_BASE + 0x40 * i)
        regions += [arch[0], arch[1], (MOTS, bytes(mots))]
        for i, count in enumerate(counts or frames):
            regions.append((MOTION_BASE + 0x40 * i, blob(0x40, {4: count})))
        regions += lane_archive_regions()
        stubs = [Stub(0x8304C8, regs=("ecx",), args=1, pop=4),
                 PoseStub(0x82FACC, regs=("ecx",), args=3, pop=12),
                 Stub(0x82F9C4, deref=[("ecx", 12), ("edx", 12)]),
                 Stub(0x782868, args=1, deref=[(0, 12)], st0=True, ret=[fbits(v) for v in lengths]),
                 Stub(0x6494A0, args=1, ret=[archive]), Stub(0x6494AC, args=1, ret=[textures]),
                 Stub(0x8581C5, args=1, ret=list(allocs)), Stub(0x52D584, regs=("ecx",), args=2, pop=8)]
        return run(read, 0x645884, 543, regions, stubs, registers={"fpcw": X87_DOUBLE}, patches=[(POSES, pose_table(poses))],
                   poses=[v for pose in poses for v in pose])

    def poses(n):
        return [(fbits(1.0 + k), fbits(2.0 * k), fbits(-3.0 + 0.5 * k)) for k in range(n)]

    lens = [1.5, 2.25, 0.5, 4.0, 3.0, 0.75, 1.0, 2.0]
    # frames of the five lane motions: 1 (no loop), 2 (one pass), 3 (three passes), 4, 3.
    vectors.append(vector([1, 1, 1, 1, 1], lens, poses(40), LANE_ARCH))
    vectors.append(vector([2, 2, 2, 2, 2], lens, poses(40), LANE_ARCH))
    vectors.append(vector([3, 2, 4, 1, 3], lens, poses(40), LANE_ARCH, allocs=(0x40950000, 0, 0x40950100, 0x40950200, 0)))
    vectors.append(vector([4, 3, 2, 2, 3], [0.5] * 16, poses(40), 0))
    vectors.append(vector([2, 1, 3, 1, 2], [3.0, 0.25, 1.75, 6.5], poses(40), LANE_ARCH, textures=0))
    vectors.append(vector([3, 2, 3, 2, 3], [100.0, 0.125, 9.5, 8.5, 7.5], poses(40), LANE_ARCH, allocs=(0,)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The door destructors.

def destroy_vectors(read):
    """The destructors of the base door and its variants, with their deleting forms."""
    vectors = []
    common = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x7B4AEC, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for entry in (0x645C4C, 0x645BFC, 0x645CD8, 0x645D4C, 0x645DC0):
        size = 102 if entry == 0x645C4C else 77
        vectors.append(run(read, entry, size, [(OBJ, blob(0x100))], common, ecx=OBJ))
    for entry in (0x645BB4, 0x645BD8, 0x645CB4, 0x645D28, 0x645D9C):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, entry, 33, [(OBJ, blob(0x100))], common, ecx=OBJ, stack=[flags]))
    holder = [Stub(0x7A7C2C, args=1, pop=4), Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for handle in (0, 0x40990000):
        for system in (0, 5):
            regions = [(OBJ, blob(0x300, {0x250: handle})), (G_HANDLES, dword(system))]
            vectors.append(run(read, 0x645E34, 121, regions, holder, ecx=OBJ))
    for flags in (0, 1, 0xFFFFFFFE, 0xFFFFFFFF):
        regions = [(OBJ, blob(0x300, {0x250: 0x40990000})), (G_HANDLES, dword(1))]
        vectors.append(run(read, 0x645E10, 33, regions, holder, ecx=OBJ, stack=[flags]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The door states, sounds, view check and draw.

def state_vectors(read):
    """The state virtuals, the sounds, the dispatch, the view check and the draw."""
    vectors = []

    def door(state=0, timer=0.0, rate=0.5, sig1=0x11, sig2=0x22, view=(0x44, 0x55), flags=0xFFFF0000):
        return [(OBJ, blob(0x100, {0: VTABLE, 0x38: fbits(1.0), 0x3C: fbits(2.0), 0x40: fbits(3.0), 0x60: 0x4321, 0xA4: TASK,
                                   0xAC: state, 0xB4: fbits(timer), 0xB8: RECORD})),
                (VTABLE, vtable({off: addr for off, addr in SLOT.items()})), (TASK, blob(0x40, {0x18: flags})),
                (RECORD, blob(0x40, {0: fbits(rate), 4: sig1, 8: sig2, 0x14: view[0], 0x18: view[1]}))]

    def stubs(cond=(0,), view=0x77, **rets):
        result = [Stub(SLOT[0x24], regs=("ecx",), args=2, pop=8, ret=[view]), Stub(SLOT[0x30], regs=("ecx",), args=1, pop=4, ret=list(cond))]
        for off in (0x34, 0x38, 0x3C, 0x40, 0x44, 0x48, 0x4C, 0x50):
            result.append(Stub(SLOT[off], regs=("ecx",), ret=[rets.get(f"s{off:x}", 0x1000 + off)]))
        result.append(Stub(0x814298, args=4))
        return result

    # 0x00645EB0: the closed state.
    for cond in (0, 1, 0xFFFFFFFF):
        for flags in (0xFFFFFFFF, 0x1, 0x0):
            vectors.append(run(read, 0x645EB0, 57, door(flags=flags), stubs(cond=(cond,)), ecx=OBJ))
    # 0x00645EEC: the closing state.
    for cond in (1, 0):
        for timer, rate in ((5.0, 0.5), (0.5, 0.5), (0.25, 0.5), (0.0, 0.0), (1.0, 1.0), (-1.0, 0.5), (3.0, -1.0), (1.0e20, 1.0)):
            vectors.append(run(read, 0x645EEC, 112, door(state=3, timer=timer, rate=rate, flags=0x12345678), stubs(cond=(cond,)), ecx=OBJ,
                               registers={"fpcw": X87_DOUBLE}))
    nan = struct.unpack("<f", struct.pack("<I", 0x7FC00000))[0]
    vectors.append(run(read, 0x645EEC, 112, door(state=3, timer=nan, rate=0.5), stubs(cond=(0,)), ecx=OBJ, registers={"fpcw": X87_DOUBLE}))
    # 0x00645F5C: the open state.
    for cond in (0, 1, 0x99):
        vectors.append(run(read, 0x645F5C, 42, door(state=2), stubs(cond=(cond,)), ecx=OBJ))
    # The sounds.
    for entry in (0x645F88, 0x645FA0):
        vectors.append(run(read, entry, 22, door(), stubs(), ecx=OBJ))
    # 0x00645FB8: the dispatch.
    for state in (0, 1, 2, 3, 4, 0xFFFFFFFF, 0x100):
        vectors.append(run(read, 0x645FB8, 49, door(state=state), stubs(), ecx=OBJ))
    # 0x00645FEC: the view check.
    for view in (0, 1, 0xDEAD):
        vectors.append(run(read, 0x645FEC, 18, door(view=(0x1234, 0x5678)), stubs(view=view), ecx=OBJ))
    # 0x006461F8: the draw.
    for view in (0, 1):
        for frame in (0.0, 3.25):
            regions = door(timer=frame) + [(G_LANES, blob(G_LANES_SIZE, {0x50: 0x40910000, 0x54: ARCH}, seed=0))] + archive_regions()
            draw_stubs = stubs(s50=view) + [Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
                           Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82DA80)]
            vectors.append(run(read, 0x6461F8, 95, regions, draw_stubs, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The door constructors and factories.

def construct_vectors(read):
    """The base door constructor, the scaled variant constructor and the two factories."""
    vectors = []
    entity = Stub(0x7B4B48, regs=("ecx",), args=1, pop=4)
    colliders = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)])
    ctor_stubs = [entity, Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), colliders, Stub(0x7B4F54, regs=("ecx",))]
    template = [image(read, 0x935A94, 0x30), image(read, 0xB2F6A0, 0x20)]

    for args in ((0x12345678, 0x9ABCDEF0, 0x1111, 0x2222), (0, 0xFFFFFFFF, 0, 0xFFFFFFFF)):
        record = blob(0x40, {0xC: args[2], 0x10: args[3]})
        regions = [(OBJ, blob(0x100)), (RECORD, record)] + template
        vectors.append(run(read, 0x6460D8, 288, regions, ctor_stubs, ecx=OBJ, stack=[args[0], args[1], RECORD]))

    def scaled(frames):
        regions = ([(OBJ, blob(0x100)), (G_LANES, blob(G_LANES_SIZE, {0x54: ARCH}, seed=0)), image(read, 0x9C7100, 4),
                    image(read, 0x935AC4, 0x20)] + template)
        arch = archive_regions()
        mots = bytearray(bytes(0x80))
        struct.pack_into("<I", mots, 0x54, MOTION_BASE)
        regions += [arch[0], arch[1], (MOTS, bytes(mots)), (MOTION_BASE, blob(0x40, {4: frames}))]
        return regions

    for frames in (5, 1, 0, 0x80000001, 0x7FFFFFFF, 0xFFFFFFFF, 100):
        vectors.append(run(read, 0x64607C, 92, scaled(frames), ctor_stubs, ecx=OBJ, stack=[0xAAAA5555, 0x5555AAAA],
                           registers={"fpcw": X87_DOUBLE}))

    for allocation in (OBJ, 0):
        stubs = [Stub(0x5CABA4, args=1, ret=[allocation])] + ctor_stubs
        regions = scaled(7) + [(G_PARENT, dword(0x40FFFF00))]
        vectors.append(run(read, 0x646000, 0x7C, regions, stubs, stack=[0x13572468], registers={"fpcw": X87_DOUBLE}))
    for allocation in (OBJ, 0):
        stubs = [Stub(0x5CABA4, args=1, ret=[allocation]), Stub(0x6462D4, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(read, 0x646258, 0x7C, [(OBJ, blob(0x100)), (G_PARENT, dword(0x40FFFF00))], stubs, stack=[0x24681357]))
    return vectors
