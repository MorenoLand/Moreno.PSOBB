"""Batch 232 tag cm: the lobby billboard script parser, 0x00671384 (2184 bytes).

The parser reads the text of data\\lobby_billboard.prc in three passes (count the sections, count the frame lines of each,
fill the records). The scan, compare and allocation callees are logging stubs whose results come from per-vector lists;
the matrix and vertex callees are plain logging stubs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

OBJ = 0x40100000
TEXT = 0x40110000
RECORDS = 0x40300000
FRAMES = 0x40310000
AREA = 0x00AAFC98
TABLES = 0x42000000
SENTINEL = 0x7FA5A5A5
X87 = {"fpcw": 0x027F}
ENTRY = 0x00671384
SIZE = 2184

START, ANIME, END = b"start\t", b"anime\t", b"end"
NAN = 0x7FC00000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


class ListStub(Stub):
    """A logging stub whose eax comes from a table of up to 256 values and which can write per-call values through pointer arguments.

    returns: eax per call. writes: {argument index: [dword per call, or SENTINEL to skip]}. The tables live in patched memory.
    """

    def __init__(self, ident, base, returns=(), writes=None, **kw):
        super().__init__(ident, **kw)
        self.base, self.returns, self.write_lists = base, list(returns), writes or {}

    def patches(self):
        """The unrecorded table memory of this stub."""
        pad = lambda values: b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in (values + [values[-1] if values else 0] * 256)[:256])
        result = [(self.base, pad(self.returns))]
        for index, values in sorted(self.write_lists.items()):
            result.append((self.base + 0x400 * (1 + index), pad(values)))
        return result

    def code(self, page):
        blob = Stub.code(self, page)
        counter = page + 0x3C0
        head, tail = blob[:0x380].rstrip(b"\xcc"), blob[0x380:]
        old = b"\x8b\x04\x95" + struct.pack("<I", page + 0x380)
        if head.count(old) != 1:
            raise ValueError("return table reference not found")
        head = head.replace(old, b"\x8b\x04\x95" + struct.pack("<I", self.base))
        extra = b""
        if self.write_lists:
            extra += b"\x8b\x15" + struct.pack("<I", counter)
            for index in sorted(self.write_lists):
                extra += b"\x8b\x4c\x24" + bytes([4 + 4 * index])
                extra += b"\x8b\x04\x95" + struct.pack("<I", self.base + 0x400 * (1 + index))
                extra += b"\x3d" + struct.pack("<I", SENTINEL) + b"\x74\x02\x89\x01"
        marker = b"\x8b\x15" + struct.pack("<I", counter)
        if head.count(marker) != 1:
            raise ValueError("counter load not found")
        head = head.replace(marker, extra + marker)
        if len(head) > 0x380:
            raise ValueError("stub body too long")
        return head.ljust(0x380, b"\xcc") + tail


def strncmp(line, literal, count):
    """The sign of strncmp(line padded with zeros, literal, count)."""
    line = line.ljust(128, b"\0")
    for k in range(count):
        if line[k] != literal[k]:
            return 1 if line[k] > literal[k] else 0xFFFFFFFF
    return 0


def read_lines(text, length):
    """The lines the parser cuts out of the text (at most 128 bytes, newline included)."""
    lines, position, consumed = [], 0, 0
    while consumed < length:
        buffer = bytearray()
        while True:
            buffer.append(text[position])
            position += 1
            consumed += 1
            if buffer[-1] == 10 or len(buffer) >= 128 or consumed >= length:
                break
        lines.append(bytes(buffer))
    return lines


def model(text, length, sections, frames):
    """Follow the three passes and return (compare results, scan values, allocation sizes, frames per record)."""
    compare, scan, sizes = [], [], []
    lines = read_lines(text, length)
    count = 0
    for line in lines:
        result = strncmp(line, START, 6)
        compare.append(result)
        count += result == 0
    if count == 0:
        return compare, scan, sizes, []
    counts, state, record = [0] * count, 0, 0
    for line in lines:
        if state == 0:
            result = strncmp(line, START, 6)
            compare.append(result)
            state = 1 if result == 0 else 0
        else:
            first = strncmp(line, ANIME, 6)
            compare.append(first)
            if first == 0:
                counts[record] += 1
            last = strncmp(line, END, 3)
            compare.append(last)
            if last == 0:
                state, record = 0, record + 1
    state, section, taken = 0, 0, 0
    for line in lines:
        if state == 0:
            result = strncmp(line, START, 6)
            compare.append(result)
            if result == 0:
                scan.append(sections[min(section, len(sections) - 1)])
                section += 1
                state = 1
        else:
            first = strncmp(line, ANIME, 6)
            compare.append(first)
            if first == 0:
                scan.append(frames[min(taken, len(frames) - 1)])
                taken += 1
            last = strncmp(line, END, 3)
            compare.append(last)
            if last == 0:
                state = 0
    return compare, scan, [c for c in counts if c], counts


def image_of(read, text, length, area, pad=0x40):
    """The regions every vector shares."""
    body = fill(0x40, 0x5A)
    return [(OBJ, body), (TEXT, text + bytes([0x77]) * pad), (RECORDS, bytes(0x6C * 10 + 0x20)), (FRAMES, bytes(0x200)),
            (AREA, dword(area)), (0x0093A300, read(0x0093A300, 0xB0))]


def vector(read, text, area=5, length=None, sections=(), frames=(), extra_regions=()):
    """One vector over the given script text."""
    length = len(text) if length is None else length
    sections = list(sections) or [(1.0, 2.0, 3.0, 4.0, 6.0, 90.0, 45.0)]
    frames = list(frames) or [(5, 3)]
    sections_bits = [[bits(v) if isinstance(v, float) else v for v in s] for s in sections]
    compare, scan, sizes, counts = model(text, length, sections_bits, frames)
    scan_list = scan
    new = [RECORDS] + [FRAMES + 0x20 * k for k in range(len([c for c in counts if c]))]
    float_writes = {index: [] for index in range(2, 9)}
    for entry in scan_list:
        for index in range(2, 9):
            float_writes[index].append(entry[index - 2] if index - 2 < len(entry) else SENTINEL)
    stubs = [
        ListStub(0x008598C0, TABLES, returns=compare, args=3, deref=[(0, 6)]),
        ListStub(0x00859B7A, TABLES + 0x4000, writes=float_writes, args=4, deref=[(0, 122)]),
        Stub(0x008581C5, args=1, ret=new),
        Stub(0x0086B688, args=3),
        Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x00830CD8, regs=("ecx",)),
        Stub(0x008316B4, regs=("ecx",), deref=[("edx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082E9E4, regs=("ecx", "edx")),
        Stub(0x00835C3C, args=2, deref=[(0, 12)]),
    ]
    patches = [p for stub in stubs if isinstance(stub, ListStub) for p in stub.patches()]
    regions = image_of(read, text, length, area) + list(extra_regions)
    return scenario(read, ENTRY, SIZE, regions, stubs, ecx=OBJ, stack=[TEXT, length], registers=X87, patches=patches,
                    compare=compare, scan=scan_list, new=new)


def section(x=1.0, y=2.0, z=3.0, w=4.0, h=6.0, yaw=90.0, pitch=45.0):
    return (x, y, z, w, h, yaw, pitch)


def script(*parts, newline=b"\n"):
    """Join script lines."""
    return b"".join(p + newline for p in parts)


def generate(read):
    vectors = []
    ok = script(b"start\t1\t2\t3\t4\t6\t90\t45", b"anime\t5\t3", b"anime\t7\t4", b"end")

    # area guard: only 1..9 parses
    for area in (0, 0xFFFFFFFF, 0xFFFFFFFB, 10, 11, 0x7FFFFFFF, 0x80000000):
        vectors.append(vector(read, ok, area=area))
    for area in (1, 9):
        vectors.append(vector(read, ok, area=area))

    # length and count guards
    vectors.append(vector(read, ok, length=0))
    vectors.append(vector(read, script(b"hello", b"world", b"anime\t1\t2", b"end"), length=None))
    vectors.append(vector(read, b"start", length=5))
    vectors.append(vector(read, b"x", length=1))
    vectors.append(vector(read, script(b"start\t1\t2\t3\t4\t6\t90\t45", b"anime\t9\t9", b"end"), length=7))

    # the two flag bytes and the rectangle row come from the first frame value; frame pair is (accumulate, value)
    for value in (0, 7, 8, 9, 10, 18, 19, 25, 79, 80, 88, 89, 99, 100, 127, 128, 129, 200, 246, 255, 256 + 17, 0x1234):
        vectors.append(vector(read, script(b"start\t1\t1\t1\t2\t2\t0\t0", b"anime\t3\t%d" % value, b"anime\t4\t5", b"end"),
                              frames=[(3, value), (4, 5)]))

    # float sections: sign, scale, angle conversion and non-finite values
    floats = [
        section(), section(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0), section(-1.5, 2.5, -3.5, -4.0, -8.0, -90.0, -45.0),
        section(1.0e10, -1.0e10, 7.0, 3.0e38, 3.0e38, 1.0e10, -1.0e10), section(1.0, 2.0, 3.0, 1.0e-40, -1.0e-40, 1.0e-30, 5.0e-6),
        section(0.5, 0.25, 0.125, 3.0, 5.0, 360.0, 180.0), section(1.0, 1.0, 1.0, 7.0, 9.0, 32767.99, 32768.0),
        section(1.0, 1.0, 1.0, 2.0, 3.0, 4.0e4, -4.0e4), section(1.0, 1.0, 1.0, 2.0, 3.0, 0.0054931640625, -0.0054931640625),
        (NAN, 0x7FC00001, 0xFFC00000, NAN, 0xFFC00123, NAN, NAN), (0x7F800000, 0xFF800000, 0, 0x7F800000, 0xFF800000, 0x7F800000, 0xFF800000),
        (0x80000000, 0x80000000, 0x80000000, 0x80000000, 0x80000000, 0x80000000, 0x80000000),
        section(1.0, 2.0, 3.0, 4.0, 6.0, 5.9e9, -5.9e9),
    ]
    for item in floats:
        vectors.append(vector(read, ok, sections=[item], area=7))

    VALUES = len(vectors)
    # several sections: positions, states and record advancing
    multi = script(b"start\t1", b"anime\t1\t10", b"end", b"start\t2", b"anime\t2\t20", b"anime\t3\t30", b"anime\t4\t40", b"end",
                   b"start\t3", b"anime\t5\t55", b"end")
    vectors.append(vector(read, multi, sections=[section(), section(5.0, 6.0, 7.0, 8.0, 9.0, 10.0, 11.0), section(-1.0, -2.0, -3.0, 1.0, 2.0, 270.0, 30.0)],
                          frames=[(1, 10), (2, 20), (3, 30), (4, 40), (5, 55)]))
    # everything outside a section is ignored; start inside a section is only counted by the first pass
    messy = script(b"junk", b"anime\t1\t1", b"end", b"start\t1", b"start\t2", b"anime\t6\t6", b"end", b"end", b"anime\t7\t7", b"start\t3",
                   b"anime\t8\t8", b"anime\t9\t9", b"end", b"start\t4", b"anime\t1\t2")
    vectors.append(vector(read, messy, frames=[(6, 6), (8, 8), (9, 9), (1, 2)]))
    # a section left open at the end of the text keeps its frames but is never closed
    vectors.append(vector(read, script(b"start\t1", b"anime\t1\t2", b"anime\t2\t3"), frames=[(1, 2), (2, 3)]))
    # exact prefix tests: wrong case, missing tab, prefixes and extra text
    prefixes = script(b"START\t1", b"start 1", b"star\t1", b"start\t1", b"ANIME\t1\t1", b"anime 1 1", b"anime\t3\t4", b"enx", b"en", b"END", b"end of file")
    vectors.append(vector(read, prefixes, frames=[(3, 4)]))
    # line endings: carriage returns, a missing final newline, empty lines, a truncated length inside a line
    vectors.append(vector(read, script(b"start\t1\t2", b"anime\t3\t9", b"", b"end", newline=b"\r\n"), frames=[(3, 9)]))
    vectors.append(vector(read, b"start\t1\nanime\t2\t3\nend", frames=[(2, 3)]))
    vectors.append(vector(read, b"\n\n\nstart\t1\n\n\nanime\t2\t3\n\nend\n\n", frames=[(2, 3)]))
    vectors.append(vector(read, b"start\t1\nanime\t2\t3\nend\n", length=17, frames=[(2, 3)]))
    vectors.append(vector(read, b"start\t1\nanime\t2\t3\nend\n", length=1))
    vectors.append(vector(read, b"start\t1\nanime\t2\t3\nen", frames=[(2, 3)]))
    # lines that fill the 128 byte buffer: cut without a newline, then the rest is the next line
    long = b"start\t" + b"1\t" * 80
    vectors.append(vector(read, script(long, b"anime\t4\t5", b"end"), frames=[(4, 5)]))
    exact = b"anime\t" + b"7" * 121
    vectors.append(vector(read, script(b"start\t1", exact, b"end"), frames=[(1, 2)]))
    seven = b"anime\t" + b"7" * 122
    vectors.append(vector(read, script(b"start\t1", seven + b"end", b"x"), frames=[(1, 2)]))
    vectors.append(vector(read, script(b"start\t1", b"a" * 127, b"anime\t2\t3", b"x" * 300, b"end"), frames=[(2, 3)]))
    vectors.append(vector(read, b"start\t1\n" + b"anime\t2\t3\n" + b"z" * 128 + b"end\n", frames=[(2, 3)]))
    # frame accumulation: the running total wraps and the word pair keeps its low 16 bits
    vectors.append(vector(read, script(b"start\t1", b"anime\t0\t1", b"anime\t0\t2", b"anime\t0\t3", b"end"),
                          frames=[(0x7FFFFFF0, 1), (0x20, 2), (0x00010000, 3)]))
    vectors.append(vector(read, script(b"start\t1", b"anime\t0\t1", b"anime\t0\t2", b"end"), frames=[(0xFFFFFFFF, 1), (0xFFFFFFFE, 2)]))
    # many records in one script (the unused record after the last one is read by the original)
    many = b"".join(script(b"start\t%d" % k, b"anime\t%d\t%d" % (k, k * 7), b"end") for k in range(1, 9))
    vectors.append(vector(read, many, sections=[section(float(k), float(k + 1), float(k + 2), float(k), float(k + 1), float(k * 30), float(k * 10)) for k in range(8)],
                          frames=[(k, k * 7) for k in range(1, 9)]))
    # a section with no frame line reads address zero in the original; map a word there
    vectors.append(vector(read, script(b"start\t1", b"end"), extra_regions=[(0, struct.pack("<II", 0x1234ABCD, 0))]))
    write("00671384_lobby_billboard_values.json", vectors[:VALUES])
    write("00671384_lobby_billboard_text.json", vectors[VALUES:])
    return vectors
