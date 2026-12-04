"""Batch 206, tag ar: 0x006462D4..0x006472C8, the proximity motion objects, the plane box object and the spawn defaults object."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
IMAGE = {}

PLAIN_VT = 0xB2F760
SOUND_VT = 0xB2F7C0
LOW_VT = 0xB2F820
BOX_VT = 0xB2F880
DEF_VT = 0xB2F928

OBJ = 0x40200000
MOTREC = 0x40300000
LINKREC = 0x40310000
CHAL = 0x40320000
PLAYER_BASE = 0x40400000
PLAYER_STRIDE = 0x1000

NAN = 0x7FC00000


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


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def vtable(address, size=0x58):
    """A vtable region read from the image."""
    return address, bytes(IMAGE["read"](address, size))


def cells(**values):
    """The extra values the test hosts replay (floats become their bits)."""
    return {name: [bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in vs] for name, vs in values.items()}


def run(read, entry, size, regions, stubs, ecx=0, edx=0, stack=(), **extra):
    """One vector."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


# ------------------------------------------------------------------------------------------------ proximity motion objects

def prox_globals(texture=0x77AA0001, challenge=0, episode=1, keep=0, flag=0):
    """The globals the proximity motion functions read."""
    return [(0xA8F430, dword(texture)), (0x9C7104, dword(0x1111A104)), (0x9C7108, dword(0x1111A108)), (0x9C710C, dword(0x1111A10C)),
            (0xA49510, dword(challenge)), (0xAAFDB8, dword(episode)), (0xAAB1CC, dword(keep)), (0xA95624, dword(flag))]


def prox_stubs(models, motions, visible, handles, modes, sessions, players, flags, distances):
    """Every callee of the proximity motion functions (the virtual targets included, except the ones in the range)."""
    return [
        Stub(0x006460D8, regs=("ecx",), args=3, pop=12), Stub(0x00645AE8, args=1, ret=list(models)), Stub(0x00645B00, args=1, ret=list(motions)),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00830B74, regs=("ecx",), args=3, pop=12),
        Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x00814298, args=4, deref=[(1, 12)], ret=list(handles)),
        Stub(0x00814664, args=3), Stub(0x006DC358, ret=list(modes)), Stub(0x0078B1C4, ret=list(sessions)),
        Stub(0x0068D5A8, args=1, ret=list(players)), Stub(0x00807E20, args=1, ret=list(flags)),
        Stub(0x007A9180, args=2, st0=True, deref=[(0, 12), (1, 12)], ret=[bits(d) for d in distances]),
        Stub(0x00645FEC, regs=("ecx",), ret=list(visible)), Stub(0x00645FB8, regs=("ecx",)), Stub(0x00645F88, regs=("ecx",)),
    ]


def prox_object(vt, fields=()):
    """A proximity object image."""
    base = [(0, vt), (4, 0x11223344), f(0x38, 1.5), f(0x3C, 2.5), f(0x40, -3.5), (0x60, 0x1234), (0xA4, LINKREC), (0xAC, 1), f(0xB0, 40.0),
            f(0xB4, 10.0), (0xB8, MOTREC)]
    return OBJ, build(0xC0, base + list(fields))


def prox_run(read, entry, size, vt=PLAIN_VT, fields=(), motion=(), stack=(), models=(0xAAA1, 0xBBB2), motions=(0xCCC1, 0xDDD2),
             visible=(1,), handles=(0x5151,), modes=(0,), sessions=(0,), players=(0, 0, 0, 0), flags=(0,), distances=(0.0,),
             pwords=(0x10, 0x20, 0x30, 0x40), globals_=None, ecx=OBJ, link_flags=0x10, challenge_state=0):
    """One proximity vector."""
    regions = [prox_object(vt, fields), vtable(vt), (MOTREC, build(0x20, [f(0, 1.0), (4, 5), f(8, 100.0)] + list(motion), 0x33)),
               (LINKREC, build(0x40, [(0x18, link_flags)], 0x44)), (CHAL, build(0x40, [(0x1C, challenge_state)], 0x45))]
    regions += globals_ or prox_globals()
    for slot in range(4):
        base = PLAYER_BASE + PLAYER_STRIDE * slot
        regions.append((base + 0x38, build(0x10, [f(0, 5.0 + slot), f(4, 6.0), f(8, 7.0)], 0x60 + slot)))
        regions.append((base + 0x3EC, dword(pwords[slot])))
    extra = cells(models=list(models), motions=list(motions), visible=list(visible), handles=list(handles), modes=list(modes),
                  sessions=list(sessions), players=list(players), flags=list(flags), distances=list(distances))
    return run(read, entry, size, regions, prox_stubs(models, motions, visible, handles, modes, sessions, players, flags, distances),
               ecx=ecx, stack=stack, **extra)


def player(slot):
    """The address of a player record."""
    return PLAYER_BASE + PLAYER_STRIDE * slot


def prox_construct_vectors(read):
    """The three constructors."""
    vectors = []
    for entry, size, vt in ((0x006462D4, 139, PLAIN_VT), (0x0064654C, 139, SOUND_VT), (0x00646770, 139, LOW_VT)):
        for count in (0, 1, 2, 17, 0x01000002, 0x80000000, 0x80000001, 0xFFFFFFFF):
            vectors.append(prox_run(read, entry, size, vt=vt, motion=[(4, count)], stack=[0x12345678, 0x0BADF00D], motions=(MOTREC,)))
    return vectors


def prox_draw_vectors(read):
    """The three draw functions."""
    vectors = []
    for entry, size, vt in ((0x00646360, 94, PLAIN_VT), (0x00646670, 129, SOUND_VT), (0x00646804, 110, LOW_VT)):
        for visible in (0, 1, 7):
            for frame in (0.0, 12.5):
                vectors.append(prox_run(read, entry, size, vt=vt, visible=(visible,), fields=[f(0xB4, frame), (0x60, 0xFFFF8000)]))
    return vectors


def prox_state_vectors(read):
    """The animation switch, the step, the stopped update and the two sounds."""
    vectors = []
    # (build mode, session kind, challenge record, challenge state, episode, keep, flag)
    cases = [
        (1, 1, 0, 0, 2, 1, 0), (1, 0, 0, 0, 2, 1, 0), (1, 2, 0, 0, 2, 1, 1), (1, 0, 0, 0, 1, 0, 0), (1, 3, CHAL, 1, 2, 1, 0),
        (0, 1, 0, 0, 1, 0, 0), (0, 0, CHAL, 1, 1, 0, 0), (0, 0, CHAL, 0xFFFFFFFF, 1, 0, 0), (0, 0, CHAL, 5, 2, 0, 0),
        (0, 0, CHAL, 0, 2, 1, 0), (0, 0, CHAL, 0, 2, 1, 1), (2, 0, CHAL, 0, 2, 1, 0), (2, 0, 0, 0, 2, 1, 5), (2, 0, 0, 0, 3, 1, 0),
        (5, 0, CHAL, 2, 2, 7, 0),
    ]
    for mode, session, challenge, state, episode, keep, flag in cases:
        common = dict(modes=(mode,), sessions=(session,), globals_=prox_globals(challenge=challenge, episode=episode, keep=keep, flag=flag),
                      challenge_state=state)
        vectors.append(prox_run(read, 0x00646614, 89, **common))
        vectors.append(prox_run(read, 0x00646478, 50, vt=SOUND_VT, **common))
        vectors.append(prox_run(read, 0x006465D8, 59, vt=SOUND_VT, fields=[(0xAC, 7)], **common))
    # The stopped update when the switch changes between its two reads.
    vectors.append(prox_run(read, 0x006465D8, 59, vt=SOUND_VT, fields=[(0xAC, 7)], modes=(1, 0), sessions=(1,)))
    vectors.append(prox_run(read, 0x006465D8, 59, vt=SOUND_VT, fields=[(0xAC, 7)], modes=(0, 1), sessions=(1,), link_flags=0x80000000))
    vectors.append(prox_run(read, 0x006465D8, 59, vt=SOUND_VT, fields=[(0xAC, 7)], modes=(1,), sessions=(1,), link_flags=0xFFFFFFFE))
    for handle in (0, 0x5151):
        vectors.append(prox_run(read, 0x006464AC, 35, vt=SOUND_VT, handles=(handle,)))
    for vt in (PLAIN_VT, LOW_VT):
        vectors.append(prox_run(read, 0x006467FC, 6, vt=vt))
    return vectors


def prox_advance_vectors(read):
    """The frame advance, the sounding update and the proximity tests."""
    vectors = []
    near = dict(players=(0, player(1), 0, 0), flags=(1,), distances=(4.0,))
    for vt in (PLAIN_VT, LOW_VT):
        # Nobody near: the state becomes 3 and the idle step runs.
        vectors.append(prox_run(read, 0x00646410, 81, vt=vt))
        for frame, step, end in ((10.0, 1.0, 40.0), (39.5, 1.0, 40.0), (39.0, 1.0, 40.0), (0.0, 0.0, 0.0), (-5.0, 0.25, -4.0), (1.0e9, 1.0, 40.0),
                                 (10.0, 2.5, 12.5)):
            vectors.append(prox_run(read, 0x00646410, 81, vt=vt, fields=[f(0xB4, frame), f(0xB0, end), (0xAC, 1)], motion=[f(0, step)], **near))
        vectors.append(prox_run(read, 0x00646410, 81, vt=vt, fields=[(0xB4, NAN), f(0xB0, 40.0)], **near))
        vectors.append(prox_run(read, 0x00646410, 81, vt=vt, fields=[f(0xB4, 3.0), (0xB0, NAN)], **near))
        vectors.append(prox_run(read, 0x00646410, 81, vt=vt, fields=[f(0xB4, 3.0), f(0xB0, 40.0)], motion=[f(8, 0.5)], **near))
    # The sounding variant idles into its stop sound.
    vectors.append(prox_run(read, 0x00646410, 81, vt=SOUND_VT))
    # The player search: every slot, the word test, the distance comparison.
    searches = [
        dict(players=(0, 0, 0, 0)),
        dict(players=(player(0), 0, 0, 0), flags=(0,)),
        dict(players=(player(0), player(1), player(2), player(3)), flags=(0, 0, 0, 0), distances=(1.0,)),
        dict(players=(player(0), 0, player(2), 0), flags=(1, 1), distances=(500.0, 4.0)),
        dict(players=(player(0), player(1), player(2), player(3)), flags=(0, 1, 0, 1), distances=(100.0, 99.0)),
        dict(players=(player(0), player(1), player(2), player(3)), flags=(1, 1, 1, 1), distances=(100.0, 100.0, 100.0, 99.99)),
        dict(players=(player(0), player(1), player(2), player(3)), flags=(1,), distances=(100.0, 100.0, 100.0, 100.0)),
        dict(players=(0, 0, 0, player(3)), flags=(1,), distances=(float("nan"),)),
        dict(players=(player(0),), flags=(1,), distances=(float("inf"),)),
    ]
    for search in searches:
        for radius in (100.0, 0.0):
            vectors.append(prox_run(read, 0x006470E0, 16, stack=[bits(radius)], **search))
        vectors.append(prox_run(read, 0x006470F0, 87, stack=[OBJ + 0x38, bits(100.0)], **search))
    # The sounding update around its 24..25 window.
    for frame in (0.0, 23.99, 24.0, 24.5, 25.0, 25.01, 30.0, -1.0, None):
        value = NAN if frame is None else bits(frame)
        for kwargs in (near, {}):
            vectors.append(prox_run(read, 0x006463C0, 78, vt=SOUND_VT, fields=[(0xB4, value), f(0xB0, 40.0)], **kwargs))
    return vectors


def scale_vectors(read):
    """The scale globals initializer."""
    vectors = []
    for seed in (0x00, 0xEE):
        regions = [(0xA8F438, fill(12, seed)), (0x9C7114, fill(4, seed))]
        vectors.append(run(read, 0x006470B4, 41, regions, []))
    return vectors


# ------------------------------------------------------------------------------------------------ plane box object

class AddStub(Stub):
    """The vector add callee (0x0082EBAC): logs its call and adds the vector at edx to the one at ecx like the original."""

    PREFIX = bytes.fromhex("d902d801d919d94204d84104d95904d94208d84108d95908")

    def code(self, page):
        """The stub body with the add in front of the logging."""
        raw = super().code(page)
        body = raw[:0x380].rstrip(b"\xcc")
        return (self.PREFIX + body).ljust(0x380, b"\xcc") + raw[0x380:]


def box_vertices(seed):
    """Ten transformed vertices (120 bytes)."""
    values = []
    for k in range(10):
        values += [k * 1.5 + 0.25 + seed, k * -0.5 + 3.0 - seed, k * 2.0 - 4.0 + seed * 0.5]
    return b"".join(struct.pack("<f", v) for v in values)


def box_stubs(verts, active, visible, roots):
    """Every callee of the box functions."""
    return [
        Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=list(visible)), Stub(0x00520D9C, ret=list(active)),
        Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x00830CD8, regs=("ecx",)), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x007A9618, args=2, deref=[(0, 36)]),
        Stub(0x0082F940, regs=("ecx", "edx"), args=2, pop=8, fills=[(0, verts)]),
        AddStub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x0082DC9C, args=1, pop=4, st0=True, ret=[bits(v) for v in roots]), Stub(0x007A7B80, regs=("ecx",), args=1, pop=4),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x00645AE8, args=1, ret=[0xA1B2C3D4]), Stub(0x00831758, regs=("ecx",)),
    ]


def box_run(read, entry, size, fields=(), stack=(), active=(1,), visible=(1,), table=0, seed=0.0, roots=(1.5, 2.5, 3.5, 4.5, 5.5, 6.5, 7.5, 8.5), texture=0x77AA0001):
    """One box vector."""
    image = bytearray(fill(0x258, 0x5A))
    for offset, value in [(0, BOX_VT), (4, 0x11223344), (0x38, bits(10.0)), (0x3C, bits(-20.0)), (0x40, bits(30.0)), (0x60, 0x2000)] + list(fields):
        struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    verts = box_vertices(seed)
    regions = [(OBJ, bytes(image)), vtable(BOX_VT, 0x40), (0x935980, bytes(IMAGE["read"](0x935980, 0x80))), (0x9C7110, dword(0x1111A110)),
               (0xAAB3F0, dword(table)), (0xA8F430, dword(texture))]
    extra = cells(active=list(active), visible=list(visible), roots=list(roots))
    extra["vertices"] = verts.hex()
    return run(read, entry, size, regions, box_stubs(verts, active, visible, roots), ecx=OBJ, stack=stack, **extra)


def box_vectors(read):
    """The box constructor, draw and rebuild."""
    vectors = []
    for active in (0, 1):
        for table in (0, 0x40500000):
            vectors.append(box_run(read, 0x006468F0, 1055, stack=[0x12345678, 0x0BADF00D], active=(active,), table=table, seed=float(active) + (1.0 if table else 0.0)))
    vectors.append(box_run(read, 0x006468F0, 1055, stack=[1, 2], active=(1,), table=0x40500000, seed=-3.25,
                           roots=(0.0, -1.0, float("inf"), float("nan"), 1.0e-3, 123456.0, 2.0, 3.0)))
    for active in (0, 1, 5):
        for visible in (0, 1):
            vectors.append(box_run(read, 0x00646D10, 23, active=(active,), visible=(visible,)))
    for visible in (0, 3):
        vectors.append(box_run(read, 0x00646D28, 82, visible=(visible,)))
        vectors.append(box_run(read, 0x00646D28, 82, visible=(visible,), fields=[(0x60, 0xFFFF0001)], texture=0))
    vectors.append(box_run(read, 0x00646D7C, 821, active=(0,), visible=(1,)))
    vectors.append(box_run(read, 0x00646D7C, 821, active=(0,), visible=(0,)))
    for seed in (0.0, 2.5, -7.75):
        vectors.append(box_run(read, 0x00646D7C, 821, active=(1,), seed=seed, table=0x40500000))
    vectors.append(box_run(read, 0x00646D7C, 821, active=(2,), seed=1.0, roots=(9.0, 8.0, 7.0, 6.0, 5.0, 4.0, 3.0, 2.0)))
    return vectors


# ------------------------------------------------------------------------------------------------ spawn defaults object

def defaults_run(read, entry, size, ecx=OBJ, stack=()):
    """One spawn defaults vector."""
    regions = [(OBJ, build(0xA0, [(0, 0x99999999), (4, 0x11223344)])), vtable(DEF_VT, 0x40)]
    stubs = [Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
             Stub(0x005C2F74, args=1)]
    return run(read, entry, size, regions, stubs, ecx=ecx, stack=stack)


def defaults_vectors(read):
    """The deleting destructor, destructor and constructor."""
    vectors = [defaults_run(read, 0x00647148, 33, stack=[flags]) for flags in (0, 1, 2, 3, 0xFFFFFFFF)]
    vectors.append(defaults_run(read, 0x0064716C, 77))
    vectors.append(defaults_run(read, 0x00647238, 141, stack=[0x12345678, 0x0BADF00D]))
    vectors.append(defaults_run(read, 0x00647238, 141, stack=[0, 0]))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("006462D4_proximity_motion_objects.json",
          prox_construct_vectors(read) + prox_draw_vectors(read) + prox_state_vectors(read) + prox_advance_vectors(read) + scale_vectors(read))
    write("006468F0_plane_box_object.json", box_vectors(read))
    write("00647148_spawn_defaults_object.json", defaults_vectors(read))
