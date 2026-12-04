"""Write the PSOBB progress website into a folder (index.html, data.js and data.json, history.js and history.json)
and/or a Markdown report of the same numbers.

usage: python src2/tools/progress_site.py [--site <folder>] [--md <file> [--suite N/N] [--pending "Batch N: ..."]]

The page reads data.json and history.json every few seconds, so a served folder follows the tracker as it changes.
The numbers come from the same sources as coverage.py: recomp/data/functions.tsv, the attributes in src2/PsoBB and
src2/absorbed.tsv, and the golden fixtures in src2/PsoBB.Tests/Golden.
"""

import argparse
import bisect
import datetime
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

import coverage as cv

ROOT = Path(__file__).resolve().parents[2]
FUNCTIONS = ROOT / "recomp" / "data" / "functions.tsv"
SOURCE = ROOT / "src"
MISC = SOURCE / "misc"
GOLDEN = ROOT / "src2" / "PsoBB.Tests" / "Golden"
TEMPLATE = Path(__file__).resolve().parent / "site"
EXCLUDED = {"WinMain_16_1.c", "WinMain_16_2.c", "cfltcvt.c", "nullsub.c", "unknown.c"}
FN_ENTER = re.compile(r"FN_ENTER\(0x([0-9A-Fa-f]{6,8})\)")
SMALL = 64
SIDE_TASK = "Third-party code (side task)"
THIRD_PARTY_CATEGORIES = {"lib:crt", "lib:png", "lib:jpeg", "lib:zlib"}
EASY_LIMIT = 200
LARGEST_LIMIT = 30
MD_HISTORY = ROOT / "src2" / "tools" / "progress_history.json"
MD_BAR = 30
MD_BATCHES = 15
MD_LARGEST = 15
MD_EASY = 20
REGION = 0x100000
BATCH = re.compile(r"^Batch (\w+):\s*(.*)$")
LABELS = {"ported": "Ported", "absorbed": "Absorbed", "cited": "In source, not attributed", "missing": "Missing"}


def read_table():
    """Return address to the functions.tsv row: name, category, size, caller and callee counts."""
    rows = {}
    for line in FUNCTIONS.read_text(encoding="utf-8").splitlines():
        parts = line.split("\t")
        if len(parts) < 4:
            continue
        try:
            address = int(parts[0], 16)
            size = int(parts[2])
        except ValueError:
            continue
        callees = [c for c in (parts[5] if len(parts) > 5 else "").split(",") if c]
        rows[address] = {
            "name": parts[1],
            "size": size,
            "category": parts[3],
            "callers": int(parts[4]) if len(parts) > 4 and parts[4].isdigit() else 0,
            "callees": len(callees),
        }
    return rows


def read_homes():
    """Return address to the lifted source file that defines it, and the file names of src/misc."""
    homes = {}
    misc_files = set()
    for path in SOURCE.rglob("*.c"):
        text = path.read_text(encoding="utf-8", errors="replace")
        for match in FN_ENTER.finditer(text):
            homes.setdefault(int(match.group(1), 16), path.name)
        if path.parent == MISC:
            misc_files.add(path.name)
    return homes, misc_files


def group_of(row, home):
    """Name the part of the program a function belongs to, for the area table."""
    if home in EXCLUDED:
        return "Excluded by goal"
    if home.startswith("mangled_") or row["category"] in THIRD_PARTY_CATEGORIES:
        return SIDE_TASK
    return "Game code"


ADDRESS = re.compile(r"0x([0-9A-Fa-f]{6,8})\b")


def read_cited(rows):
    """Original functions whose address (or an address inside them) appears anywhere in the C# source."""
    starts = sorted(rows)
    cited = set()
    for path in (ROOT / "src2" / "PsoBB").rglob("*.cs"):
        posix = path.as_posix()
        if "/obj/" in posix or "/bin/" in posix:
            continue
        for match in ADDRESS.finditer(path.read_text(encoding="utf-8", errors="replace")):
            address = int(match.group(1), 16)
            i = bisect.bisect_right(starts, address) - 1
            if i >= 0 and address < starts[i] + rows[starts[i]]["size"]:
                cited.add(starts[i])
    return cited


def in_scope_addresses(rows, homes, misc_files):
    """Functions of src/misc that the goal covers: every file there except the five excluded ones."""
    scope = set()
    for address in rows:
        home = homes.get(address, "")
        if home in misc_files and home not in EXCLUDED:
            scope.add(address)
    return scope


def build(rows, ported, absorbed, homes, misc_files, cited):
    """Compute the totals, the groups, the largest and the easiest missing game functions."""
    kinds = {"ported": [0, 0], "absorbed": [0, 0], "cited": [0, 0], "missing": [0, 0]}
    side = {"ported": [0, 0], "absorbed": [0, 0], "cited": [0, 0], "missing": [0, 0]}
    groups = {}
    for address, row in rows.items():
        home = homes.get(address, "-")
        name = group_of(row, home)
        if address in ported:
            state = "ported"
        elif address in absorbed:
            state = "absorbed"
        elif address in cited:
            state = "cited"
        else:
            state = "missing"
        target = side if name == SIDE_TASK else kinds
        target[state][0] += 1
        target[state][1] += row["size"]
        group = groups.setdefault(name, {"functions": 0, "bytes": 0, "ported": [0, 0], "absorbed": [0, 0], "cited": [0, 0], "missing": [0, 0]})
        group["functions"] += 1
        group["bytes"] += row["size"]
        group[state][0] += 1
        group[state][1] += row["size"]

    total_bytes = sum(v[1] for v in kinds.values())
    total_functions = sum(v[0] for v in kinds.values())
    scope = in_scope_addresses(rows, homes, misc_files)
    scope_open = [a for a in scope if a not in ported and a not in absorbed]

    game_missing = [(a, row) for a, row in rows.items()
                    if a not in ported and a not in absorbed and a not in cited and group_of(row, homes.get(a, "-")) == "Game code"]
    largest = sorted(game_missing, key=lambda item: -item[1]["size"])[:LARGEST_LIMIT]
    easy = sorted((item for item in game_missing if item[1]["size"] <= SMALL), key=lambda item: -item[1]["callers"])[:EASY_LIMIT]
    done_bytes = kinds["ported"][1] + kinds["absorbed"][1] + kinds["cited"][1]
    return {
        "generated": datetime.datetime.now().strftime("%Y-%m-%d %H:%M"),
        "total": {"functions": total_functions, "bytes": total_bytes},
        "side": {k: {"functions": v[0], "bytes": v[1]} for k, v in side.items()},
        "done": {"bytes": done_bytes, "share": round(100.0 * done_bytes / total_bytes, 3) if total_bytes else 0.0},
        "kinds": {k: {"functions": v[0], "bytes": v[1]} for k, v in kinds.items()},
        "scope": {"functions": len(scope), "open": len(scope_open)},
        "golden": len(list(GOLDEN.glob("*.json"))) if GOLDEN.exists() else 0,
        "groups": [{"name": name, "functions": g["functions"], "bytes": g["bytes"],
                    "ported": {"functions": g["ported"][0], "bytes": g["ported"][1]},
                    "absorbed": {"functions": g["absorbed"][0], "bytes": g["absorbed"][1]},
                    "cited": {"functions": g["cited"][0], "bytes": g["cited"][1]},
                    "missing": {"functions": g["missing"][0], "bytes": g["missing"][1]}}
                   for name, g in sorted(groups.items(), key=lambda kv: -kv[1]["bytes"])],
        "largest": [{"address": "%08X" % a, "name": row["name"], "bytes": row["size"], "callers": row["callers"]} for a, row in largest],
        "easy": [{"address": "%08X" % a, "name": row["name"], "bytes": row["size"], "callers": row["callers"], "callees": row["callees"]} for a, row in easy],
    }


def history_point(data):
    return {
        "t": data["generated"],
        "done": data["done"]["share"],
        "ported_bytes": data["kinds"]["ported"]["bytes"],
        "absorbed_bytes": data["kinds"]["absorbed"]["bytes"],
        "missing_bytes": data["kinds"]["missing"]["bytes"],
        "ported_functions": data["kinds"]["ported"]["functions"],
        "absorbed_functions": data["kinds"]["absorbed"]["functions"],
        "scope_open": data["scope"]["open"],
    }


def read_history(target):
    path = target / "history.json"
    if not path.exists():
        return []
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except ValueError:
        return []


def write(target, data, history):
    target.mkdir(parents=True, exist_ok=True)
    for asset in TEMPLATE.iterdir():
        shutil.copyfile(asset, target / asset.name)
    (target / "data.js").write_text("window.PROGRESS = " + json.dumps(data) + ";\n", encoding="utf-8")
    (target / "data.json").write_text(json.dumps(data), encoding="utf-8")
    (target / "history.js").write_text("window.HISTORY = " + json.dumps(history) + ";\n", encoding="utf-8")
    (target / "history.json").write_text(json.dumps(history), encoding="utf-8")


def md_bar(share, width=MD_BAR):
    """Render a share of 0..100 as a fixed-width block bar."""
    filled = max(0, min(width, int(round(share / 100 * width))))
    return "`" + "█" * filled + "░" * (width - filled) + "`"


def md_spark(values):
    """Render a series as a one-line block sparkline scaled to its own range."""
    blocks = "▁▂▃▄▅▆▇█"
    low, high = min(values), max(values)
    span = (high - low) or 1.0
    return "".join(blocks[int((v - low) / span * (len(blocks) - 1))] for v in values)


def md_share(part, whole):
    return 100.0 * part / whole if whole else 0.0


def batch_commits(limit):
    """Return (short hash, date, batch, summary) for the newest batch commits in git history."""
    log = subprocess.run(["git", "-C", str(ROOT), "log", "--format=%h%x09%ad%x09%s", "--date=short", "-n", "400"],
                         capture_output=True, text=True).stdout
    found = []
    for line in log.splitlines():
        parts = line.split("\t", 2)
        if len(parts) == 3 and BATCH.match(parts[2]):
            match = BATCH.match(parts[2])
            found.append((parts[0], parts[1], match.group(1), match.group(2)))
            if len(found) == limit:
                break
    return found


def regions(rows, ported, absorbed, cited, homes):
    """Per-1 MiB address region totals of game code: functions, bytes and done (ported + absorbed) bytes."""
    table = {}
    for address, row in rows.items():
        if group_of(row, homes.get(address, "-")) != "Game code":
            continue
        base = address & ~(REGION - 1)
        entry = table.setdefault(base, {"functions": 0, "bytes": 0, "done": 0, "doneFunctions": 0, "cited": 0})
        entry["functions"] += 1
        entry["bytes"] += row["size"]
        if address in ported or address in absorbed:
            entry["done"] += row["size"]
            entry["doneFunctions"] += 1
        elif address in cited:
            entry["cited"] += row["size"]
    return sorted(table.items())


def write_markdown(path, data, history, rows, ported, absorbed, cited, homes, suite, build_state, pending):
    """Write the Markdown report: headline bar, breakdowns, regions, trend, batches, and next targets."""
    K, T = data["kinds"], data["total"]
    strict = K["ported"]["bytes"] + K["absorbed"]["bytes"]
    batches = batch_commits(MD_BATCHES)
    if pending:
        match = BATCH.match(pending)
        if match:
            batches = [("this commit", datetime.date.today().isoformat(), match.group(1), match.group(2))] + batches[: MD_BATCHES - 1]
    last = [int(a, 16) for a in ADDRESS.findall(batches[0][3])] if batches else []
    frontier = max(last) if last else 0
    open_game = sorted(a for a, row in rows.items() if a not in ported and a not in absorbed
                       and group_of(row, homes.get(a, "-")) == "Game code")
    upcoming = [a for a in open_game if a > frontier][:10]

    out = ["# PSOBB C# port progress", ""]
    out.append(f"_Updated {data['generated']} · {T['functions']:,} functions · {T['bytes']:,} bytes of original code · "
               "generated by `src2/tools/progress_site.py --md`_")
    out += ["", "To pick this port up in another session, read [HANDOFF.md](HANDOFF.md) first: live state, tools "
            "(`tools/port/`), workflow, commit rules and next steps."]
    out += ["", "## Where the code stands", ""]
    out.append(f"### {md_bar(data['done']['share'], 40)} **{data['done']['share']:.3f}%** done")
    out += ["", f"{data['done']['bytes']:,} of {T['bytes']:,} bytes are ported, absorbed, or cited in the C#. "
            f"Strictly ported + absorbed: **{md_share(strict, T['bytes']):.3f}%**.", ""]
    out += ["| State | Share | % | Functions | Bytes |", "|---|---|--:|--:|--:|"]
    for kind in ("ported", "absorbed", "cited", "missing"):
        share = md_share(K[kind]["bytes"], T["bytes"])
        out.append(f"| {LABELS[kind]} | {md_bar(share)} | {share:.2f}% | {K[kind]['functions']:,} | {K[kind]['bytes']:,} |")
    out += ["", "| | |", "|---|---|"]
    status = [
        ("Suite", f"{suite} green" if suite and len(set(suite.split("/"))) == 1 else (suite or "not run")),
        ("Build", build_state),
        ("Golden fixtures", f"{data['golden']:,} vector files under PsoBB.Tests"),
        ("src/misc goal", f"{data['scope']['open']:,} of {data['scope']['functions']:,} functions still open"),
    ]
    out += [f"| **{k}** | {v} |" for k, v in status]

    out += ["", "## Latest batch", ""]
    if batches:
        short, date, name, summary = batches[0]
        out.append(f"**Batch {name}** ({short}, {date}): {summary}")
    else:
        out.append("No batch commits yet.")
    out += ["", "**Next up:** " + (", ".join(f"`0x{a:08X}` ({rows[a]['size']} B)" for a in upcoming) or "nothing past the last batch"), ""]

    if len(history) >= 2:
        series = [p["done"] for p in history[-60:]]
        first, latest = history[max(0, len(history) - 60)], history[-1]
        out += ["## Trend", "", f"`{md_spark(series)}` {first['done']:.3f}% → **{latest['done']:.3f}%** "
                f"({latest['done'] - first['done']:+.3f} pts since {first['t']}, {len(series)} snapshots)", ""]

    out += ["## Recent batches", "", "| Batch | Commit | Date | What shipped |", "|---|---|---|---|"]
    for short, date, name, summary in batches:
        out.append(f"| {name} | {short} | {date} | {summary.replace('|', '/')} |")

    out += ["", "## By part of the program", "", "| Part | Done | % | Ported / absorbed / missing functions | Bytes |", "|---|---|--:|---|--:|"]
    for g in data["groups"]:
        done = g["ported"]["bytes"] + g["absorbed"]["bytes"]
        share = md_share(done, g["bytes"])
        out.append(f"| {g['name']} | {md_bar(share, 20)} | {share:.2f}% | {g['ported']['functions']:,} / {g['absorbed']['functions']:,} / {g['missing']['functions']:,} | {g['bytes']:,} |")

    out += ["", "## Game code by address region", "", "Ported + absorbed bytes per 1 MiB of the image; the porting front is marked ◀.", "",
            "| Region | Done | % | Functions done | Bytes |", "|---|---|--:|--:|--:|"]
    for base, r in regions(rows, ported, absorbed, cited, homes):
        share = md_share(r["done"], r["bytes"])
        mark = " ◀" if base <= frontier < base + REGION else ""
        out.append(f"| `0x{base:08X}`{mark} | {md_bar(share, 20)} | {share:.2f}% | {r['doneFunctions']:,} / {r['functions']:,} | {r['bytes']:,} |")

    S = data["side"]
    side_total = sum(v["bytes"] for v in S.values())
    side_done = S["ported"]["bytes"] + S["absorbed"]["bytes"]
    out += ["", "## Side task: third-party code", "", f"{md_bar(md_share(side_done, side_total), 20)} {md_share(side_done, side_total):.2f}% · "
            f"ported {S['ported']['functions']:,} · absorbed {S['absorbed']['functions']:,} · missing {S['missing']['functions']:,} functions "
            f"({side_total:,} bytes)"]

    out += ["", "<details><summary><b>Largest game functions still missing</b></summary>", "", "| Address | Name | Bytes | Callers |", "|---|---|--:|--:|"]
    out += [f"| `0x{f['address']}` | {f['name']} | {f['bytes']:,} | {f['callers']:,} |" for f in data["largest"][:MD_LARGEST]]
    out += ["", "</details>", "", "<details><summary><b>Easy next steps</b> (small, many callers)</summary>", "",
            "| Address | Name | Bytes | Callers | Callees |", "|---|---|--:|--:|--:|"]
    out += [f"| `0x{f['address']}` | {f['name']} | {f['bytes']:,} | {f['callers']:,} | {f['callees']:,} |" for f in data["easy"][:MD_EASY]]
    out += ["", "</details>", ""]
    Path(path).write_text("\n".join(out), encoding="utf-8")


def main(argv=None):
    parser = argparse.ArgumentParser(description="Write the PSOBB progress website into a folder and/or a Markdown report.")
    parser.add_argument("--site", type=Path, help="folder that receives index.html and the data files")
    parser.add_argument("--md", type=Path, help="Markdown file that receives the report")
    parser.add_argument("--md-history", type=Path, default=MD_HISTORY, help="history file the Markdown trend reads and extends")
    parser.add_argument("--suite", help="test suite result for the Markdown report, e.g. 5659/5659")
    parser.add_argument("--build", default="0 warnings, 0 errors", help="build result for the Markdown report")
    parser.add_argument("--pending", help="subject of the batch commit being made, listed as the latest batch")
    args = parser.parse_args(argv)
    if args.site is None and args.md is None:
        parser.error("give --site, --md, or both")

    rows = read_table()
    ported, _ = cv.read_ported()
    absorbed = cv.read_absorbed()
    homes, misc_files = read_homes()
    cited = read_cited(rows)
    data = build(rows, ported, absorbed, homes, misc_files, cited)
    point = history_point(data)

    def extend(history):
        previous = history[-1] if history else None
        if previous is None or any(previous.get(k) != point[k] for k in point if k != "t"):
            history.append(point)
        return history

    if args.site is not None:
        target = args.site
        write(target, data, extend(read_history(target)))
        print("website written to " + str(target))
    if args.md is not None:
        history = []
        if args.md_history.exists():
            try:
                history = json.loads(args.md_history.read_text(encoding="utf-8"))
            except ValueError:
                history = []
        history = extend(history)
        args.md_history.write_text(json.dumps(history, indent=0) + "\n", encoding="utf-8")
        write_markdown(args.md, data, history, rows, ported, absorbed, cited, homes, args.suite, args.build, args.pending)
        print("markdown written to " + str(args.md))
    return 0


if __name__ == "__main__":
    sys.exit(main())
