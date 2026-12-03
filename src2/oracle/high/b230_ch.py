"""Batch 230, tag ch: 0x0066E3BC, the player linked model entity update (vtable 0x00B35940).

The single function runs for real; every callee (the neighbouring 0x0066EAD8 included) is a logging stub. Player ids are resolved through the 0x0068D5A8 stub,
whose successive results each vector lists in call order.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

ENT = 0x40200000
PA, PB, PC, PD = 0x40300000, 0x40310000, 0x40320000, 0x40330000
SLOTS = [0x40500000 + 0x100 * k for k in range(4)]
EFF = 0x40400000
G_LOCAL, G_TASKS, G_LINK, G_MASK, G_MODEFLAG = 0xA9C4F4, 0xACA344, 0xAC9D58, 0xA0F674, 0xAAB1F4
POINT = [0x3F800000, 0x40000000, 0xC0400000]


def blob(size, cells=None):
    """A zeroed region body; cells maps an offset to a dword or ("h", value) to a word."""
    data = bytearray(size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def entity(slots, model, pid=1, counter=0, state=0, flag_b4=0, effect=0, active_b8=0, ae=0, word8=0):
    """The entity record 0x00..0xBF."""
    cells = {0: 0xB35940, 8: ("h", word8), 0x38: 0x3F800000, 0x3C: 0x40000000, 0x40: 0xC0400000, 0xA0: model, 0xA4: effect, 0xA8: ("h", pid),
             0xAC: ("h", counter), 0xAE: ("h", ae), 0xB0: ("h", state), 0xB4: flag_b4, 0xB8: active_b8}
    for k, slot in enumerate(slots):
        cells[0x90 + 4 * k] = slot
    return (ENT, blob(0xC0, cells))


def player(address, model=5, word908=0x8001, kind=3, link=0x55555555):
    """The two pieces of a player record the update touches."""
    return [(address + 0x32C, blob(4, {0: ("h", kind)})), (address + 0x900, blob(0x30, {6: ("h", model), 8: ("h", word908), 0x1C: link}))]


def slot_regions(words):
    """The four slot model records (flag word at +8, bit word at +0x84)."""
    return [(s, blob(0x90, {8: ("h", w), 0x84: ("h", 0x0101)})) for s, w in zip(SLOTS, words)]


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host as call_XXXXXXXX."""
    values = [v & 0xFFFFFFFF for v in values]
    extra["call_%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def vector(read, words, players, seq, ent, active=0, create=(0,), alloc=EFF, inrange=1, busy=0, ctrl=1, pad=1, mode=3, local_id=1, modeflag=0, mask=0x20):
    """One run of the update with the stubs configured by keyword."""
    extra = {}
    stubs = [
        returns(extra, 0x68D5A8, seq or [0], args=1),
        Stub(0x736578, regs=("ecx",)),
        returns(extra, 0x80C2DC, [0x111, 0x112, 0x113, 0x114], args=1),
        returns(extra, 0x79313C, [0x221, 0x222, 0x223, 0x224], args=1),
        Stub(0x735DB8, regs=("ecx",), args=4, pop=0x10),
        Stub(0x73608C, regs=("ecx",)),
        Stub(0x736458, regs=("ecx",)),
        returns(extra, 0x73EC50, [0x333], args=1),
        returns(extra, 0x735708, list(create) or [0], args=2),
        Stub(0x8144B0, args=5),
        returns(extra, 0x5CABA4, [alloc], args=1),
        Stub(0x6E915C, regs=("ecx",), args=3, pop=0xC),
        returns(extra, 0x6E839C, [active], regs=("ecx",)),
        returns(extra, 0x66EAD8, [inrange], regs=("ecx",), args=1, pop=4),
        returns(extra, 0x689410, [busy], regs=("ecx",)),
        returns(extra, 0x694780, [ctrl], regs=("ecx",)),
        returns(extra, 0x7C1160, [pad], regs=("ecx",), args=1, pop=4),
        returns(extra, 0x7A61A4, [mode]),
        Stub(0x6EA73C, args=3, fills=[(1, b"".join(dword(v) for v in POINT))]),
        Stub(0x50B510, args=2, deref=[(0, 12)]),
        Stub(0x6854A8, regs=("ecx",), args=1, pop=4),
        Stub(0x814298, args=4),
        Stub(0x717F74),
        Stub(0x717F38),
        returns(extra, 0x80C2A4, [0x444], args=1),
        Stub(0x815590, regs=("ecx",), args=2, pop=8),
        Stub(0x7A6114),
        Stub(0x692398, regs=("ecx",), args=1, pop=4),
        Stub(0x7BA924, regs=("ecx",), args=1, pop=4),
        Stub(0x6E8388, regs=("ecx",), args=1, pop=4),
        Stub(0x6E90B8, regs=("ecx",)),
    ]
    extra["point"] = POINT
    regions = [ent, (EFF, blob(0x10, {8: ("h", 0x0100)})), (G_LOCAL, dword(local_id)), (G_TASKS, dword(0xAAAA0001)), (G_LINK, dword(0xAAAA0002)),
               (G_MASK, dword(mask)), (G_MODEFLAG, dword(modeflag))] + slot_regions(words) + players
    return scenario(read, 0x66E3BC, 0x719, regions, stubs, ecx=ENT, **extra)


def all_players(**kw):
    """The four player records, the owner's model and halfword configurable."""
    return player(PA, **kw) + player(PB, model=2, word908=0x0042) + player(PC, kind=3) + player(PD, kind=1)


def slot_vectors(read):
    """Slot refresh and creation, the unassigned id, the inactive teardown and the player-gone path."""
    out = []
    words4, mixed, zero = [4, 4, 4, 4], [0, 4, 0x10, 0], [0, 0, 0, 0]
    cases = [
        # slots, model, current model, creations, slot flag words
        ([*SLOTS], 5, 5, (), words4),
        ([*SLOTS], 5, 9, (), zero),
        ([*SLOTS], 0, 5, (), mixed),
        ([*SLOTS], 0xFFFFFFFD, 5, (), mixed),
        ([SLOTS[0], 0, SLOTS[2], 0], 5, 5, (SLOTS[1], SLOTS[3]), mixed),
        ([0, 0, 0, 0], 5, 0, (SLOTS[0], 0, SLOTS[2], SLOTS[3]), [0, 0, 0x4, 0]),
        ([0, 0, 0, 0], 0, 0, (SLOTS[0],), words4),
        ([0, 0, 0, 0], 0xFFFFFFFF, 3, (SLOTS[0],), words4),
        ([SLOTS[0], 0, SLOTS[2], SLOTS[3]], 5, 6, (SLOTS[1],), mixed),
        ([0, SLOTS[1], 0, 0], 1, 0, (SLOTS[0], SLOTS[2], SLOTS[3]), [0x10, 4, 0, 0]),
        ([0, 0, 0, 0], 5, 5, (0, 0, 0, 0), words4),
    ]
    for slots, model, current, create, words in cases:
        out.append(vector(read, words, all_players(model=model & 0xFFFF), [PA, PA, PA], entity(slots, current), create=create))
    # the unassigned id returns right after the slot loops
    out.append(vector(read, words4, all_players(model=5), [PA, PA, PA], entity([*SLOTS], 5, pid=0xFFFF), active=1))
    # the inactive teardown with and without the held effect and the activation flag
    for effect, b8, counter, state, words in ((EFF, 1, 7, 2, mixed), (0, 0, 0, 0, words4), (EFF, 0, 3, 1, zero), (0, 1, 0xFFFF, 0xFFFF, mixed)):
        out.append(vector(read, words, all_players(model=5), [PA, PA, PA], entity([*SLOTS], 5, counter=counter, state=state, effect=effect, active_b8=b8, ae=9)))
    out.append(vector(read, words4, all_players(model=0), [PA, PA, PA], entity([0, 0, 0, 0], 0, effect=EFF, active_b8=1, ae=9)))
    # the player is gone: the effect is released and every slot marked
    for effect, slots, words in ((EFF, [*SLOTS], mixed), (0, [*SLOTS], words4), (0, [0, SLOTS[1], 0, 0], zero), (EFF, [0, 0, 0, 0], words4)):
        out.append(vector(read, words, all_players(model=5), [0], entity(slots, 5, effect=effect)))
    return out


def active_vectors(read):
    """The activation state machine (the player's state block is active)."""
    out = []

    def run(seq, state, players=None, pid=1, counter=0, effect=0, b4=0, **kw):
        out.append(vector(read, [4, 4, 4, 4], players if players is not None else all_players(model=5), [PA, PA, PA] + seq,
                          entity([*SLOTS], 5, pid=pid, counter=counter, state=state, effect=effect, flag_b4=b4), active=1, **kw))

    # effect creation
    run([], 5, b4=1, effect=0)
    run([], 5, b4=1, effect=0, alloc=0)
    run([], 5, b4=1, effect=EFF)
    run([], 5, b4=0, effect=0)
    run([], 5, b4=0, effect=EFF)
    run([], 0xFFFF)
    # state 0
    run([], 0, inrange=0)
    run([0], 0)
    run([PB], 0, busy=1)
    run([PB], 0, pad=0, ctrl=2)
    run([PB], 0, mode=0xB, modeflag=1)
    run([PB, PB], 0, mode=0xB, modeflag=0, ctrl=3)
    run([PB, PB], 0, mode=3, modeflag=1, ctrl=0)
    run([PB, 0], 0, mode=4, mask=0x4000)
    # state 1
    for counter in (0, 5, 0xA, 0xB, 0x7FFF, 0xFFFF):
        run([], 1, counter=counter)
    # state 2: owner or local missing, then the full cycle in its variants
    run([0, PB], 2)
    run([PA, 0], 2)
    run([0, 0], 2)
    players = player(PA, model=7, word908=0x8001) + player(PB, model=2, word908=0x0042) + player(PC, kind=3) + player(PD, kind=1)
    for third, local_id, pid in ((PA, 1, 1), (0, 1, 1), (PA, 2, 1), (0, 5, 1), (PC, 3, 3)):
        run([PA, PB, PC, PD, 0, PC, third], 2, players=players, pid=pid, local_id=local_id)
    run([PA, PB, 0, 0, 0, 0, PA], 2, players=players, pid=1, local_id=1)
    run([PA, PB, PD, PD, PD, PD, PA], 2, players=players, pid=1, local_id=1)
    return out


def generate(read):
    """Write both fixtures of this module."""
    write("0066E3BC_player_linked_slots.json", slot_vectors(read))
    write("0066E3BC_player_linked_active.json", active_vectors(read))
