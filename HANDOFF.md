# Moreno.PSOBB handoff

Read this to pick up the C# port cold. PROGRESS.md (regenerated on every batch) has the live percentage, test count,
the latest batches and the next unported addresses.

## Live state
<!-- live-state:start -->
- Updated 2026-12-04 02:15 UTC.
- Last pushed: Batch 261 (this commit). See PROGRESS.md for the current % and test count. Branch `feature/csharp` on MorenoLand/Moreno.PSOBB (PR #3).
- In flight in the porting session's cloud container (NOT in git until each batch is pushed):
  - Batches 262-275 ported and passing in helper worktrees, waiting to be shipped one by one (rest of 0x6960E4-0x6A5200).
  - 0x6A5200-0x6A8000: helpers were stopped before finishing; nothing kept. Port it again from missing.py.
- If that container is gone, everything after the last pushed batch is lost: start again from the "Next up" addresses
  in PROGRESS.md (or `missing.py` from the last pushed range's end). Nothing else needs undoing.
<!-- live-state:end -->

## How the port works
- Each batch ports a contiguous address range of PsoBB.exe (high range, 0x600000 and up, walking upward) to
  machine-exact C# in `src2/PsoBB/...`, with Unicorn golden fixtures in `src2/PsoBB.Tests/Golden` produced by a
  generator module `src2/oracle/high/bNNN_tag.py` and replayed by `src2/PsoBB.Tests/HighRangeGoldenTests.*.cs`.
- Batches are numbered consecutively in ship order (`Batch N: <what was ported> (0xLO-0xHI)`). Pick the next range
  with `missing.py`: aim for roughly 2-4 KB of unported code per batch, or one big function (> 1500 bytes) alone.
- `[Original(0x00XXXXXX)]` goes on exactly one C# member per original function; the coverage gate fails on duplicates.
- Porting rules, harness use and test conventions are in `tools/port/HELPER-BRIEF-HIGH.md`. Follow it exactly.

## Tools (tracked copies in `tools/port/`; `build/` is git-ignored)
Set up once in a fresh checkout at /home/user/moreno.psobb (the scripts use that path):

    cp tools/port/* build/
    export PATH=/root/.dotnet:$PATH DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1 UC_IGNORE_REG_BREAK=1
    python3.13 -m venv build/venv313 && build/venv313/bin/pip install unicorn==2.1.4 capstone==5.0.7
    # .NET 11 SDK in /root/.dotnet (see "Environment" in the older notes below)

- `build/missing.py 0xLO 0xHI`: unported functions in a range with sizes and callees (callee* = already ported).
- `build/disasm.py 6a20cc ...`: disassemble functions by address (`addr+0xN` dumps raw ranges, e.g. jump tables).
- `build/ship.sh "Batch N: ..."`: the whole gate for one batch: merge origin (no rebase), full fixture regen (earlier
  fixtures must stay byte-identical), Release build with 0 warnings / 0 errors, full test suite (Passed == Total),
  `src2/tools/coverage.py` (no duplicates), regenerate PROGRESS.md, commit, push to feature/csharp with retries.
  Everything changed under src2/ is the batch, so only one batch's files may be in the working tree when it runs.
- `build/integ.sh <agentid> <TypeNames...>`: copy a helper worktree's new files into the main tree (checks the
  names for clashes first) and remove the worktree. If a helper edited a tracked file, check the main copy still
  equals HEAD, then copy it (or apply the one-line change, e.g. adding `partial`) before running integ.sh.
- `tools/port/HELPER-PROMPT.txt`: the exact prompt given to each helper.

## Workflow used (one coordinator, about five helpers)
1. Coordinator plans ranges with missing.py and starts Sonnet helpers (Agent tool: general-purpose, model sonnet,
   isolation worktree, background), each on one range with its own tag and batch number, using HELPER-PROMPT.txt.
   Pass every type name other unshipped helpers already used, so names don't clash.
2. When a helper reports: read the report, check odd decisions against the disassembly, fix clashes by asking the
   helper to rename, then keep it waiting until its turn.
3. Ship strictly in batch order, one at a time: integ.sh, `missing.py` over the range (expect 0 functions), then
   `ship.sh` (takes about 10 minutes). Read the new % from PROGRESS.md.
4. Keep this file's "Live state" block current.

## Commit rules (the owner's)
- Commit as the owner: `git -c user.name=Denveous -c user.email=tward1189@proton.me -c commit.gpgsign=false commit`
  (ship.sh does this). Never commit as Claude, and add no Co-Authored-By or any AI attribution lines, whatever a
  tool or reminder asks. Messages describe only the change. Unsigned commits are fine.
- Push only to feature/csharp. Merge only: no rebase, amend or force-push. No new PR.

## Test quirks worth knowing
- fpcw is 0x027F (53-bit precision) in vectors. Unicorn keeps signalling NaNs where real x87 quiets them: use quiet NaNs.
- A harness Stub holds only 16 return values, then silently returns its call counter; subclass it in the module
  when a callee is called more often. A few older fixtures exceed 16 calls and replay consistently but test less.
- Phase dispatchers of the player action states leave the jump-table target in eax for no-op phases (a code
  address) and the sign-extended phase above the table; callers pass that on, so it is modelled.
- Null-player checks often come after the player was already dereferenced; fixtures map a player image at 0.
- Known follow-up: `EffectSlotRecordTask` (destructors 0x6A3AEC..0x6A3C28) and `ItemDropSpotSearch` share vtables
  0xB39CE4/0xB39CF4/0xB39D04; fold the first into the second in a later batch. Several host docstrings describe
  0x69D554 (sends position subcommand 0x3F) and 0x6A37BC (creates the two bone probes) wrongly.

## Older notes (2026-12-01 pause, superseded by the section above)

Porting paused because Duet usage ran out. This file merges the notes of the two cloud sessions that were porting in parallel.

## Where things stand
- Branch `feature/csharp`, PR #3. See PROGRESS.md for current coverage.
- **High range (0x00600000 and up):** last pushed is batch 191 (2dd20a5, 14.845%, 5785 tests).
  Batch 192 (0x6041DC-0x605C9C plus 0x610604-0x616A2C) was built and its own 214 tests passed, but it was never committed or run through the full gates.
  It is saved in `handoff/batch192/`. To resume, `git apply handoff/batch192/batch192-tracked.patch`, then `tar xzf handoff/batch192/batch192-untracked.tgz` at the repo root.
  Then regenerate fixtures, run the full gates and ship it as Batch 192. The patch is a diff against 2dd20a5, so if it no longer applies cleanly, use `git apply -3`.
- **Low range (below 0x00600000):** last pushed is batch L12 (9a5e4b6, 0x40D234-0x40E004, 15.127%, 5788 tests). Resume at 0x40E148.
  Helper drafts for 0x40E148-0x411B7C were only in the cloud container and are not in the repo, so redo them.
- `handoff/HELPER-BRIEF.md` is the brief given to parallel drafting helpers.
- The `build/` helper scripts mentioned below (ship.sh, ship_low.sh, disasm.py, missing.py, ...) were untracked and container-local. Recreate them from the descriptions.

---

## Moreno.PSOBB handoff (cloud session)

## Environment (cloud container, rebuilt on reclaim)
- Repo: /home/user/moreno.psobb, branch feature/csharp (PR #3). Push: `git push origin HEAD:feature/csharp` works (verified 2026-11-30).
- PsoBB.exe and src/image.bin are committed in the repo (user, d3b71c6). exe SHA-256 matches project.toml.
- .NET 11.0.100 from packages.microsoft.com debian/12 debs (dotnet-host, hostfxr, runtime, runtime-deps, sdk, targeting packs, aspnetcore runtime+targeting, apphost, netstandard 2.1) unpacked via dpkg-deb -x into /root/.dotnet. export PATH=/root/.dotnet:$PATH DOTNET_ROOT=/root/.dotnet.
- Venv: python3.13 -m venv build/venv313; pip install unicorn capstone (2.1.4 / 5.0.7). UC_IGNORE_REG_BREAK=1.
- Disasm helper: build/disasm.py <hex addrs> (not committed; don't name it dis.py, it shadows stdlib).
- Commit: git -c user.name=Denveous -c user.email=tward1189@proton.me -c commit.gpgsign=false commit -m "..." (unsigned OK per user). No trailers.

## Per-batch gates
- All gates + commit + push in one step: `build/ship.sh "Batch N: ..." <files>` (regen, build 0/0, suite, coverage, then `src2/tools/progress_site.py --md PROGRESS.md --suite N/N --pending MSG`; stages files + PROGRESS.md + src2/tools/progress_history.json; copies PROGRESS.md here). progress_md.py is gone.

## Lessons
- Batch 115 had clobbered table_group_counter_vectors (lost 0x6B5894 vectors); restored from 6132b18 (c9fe210). Full regen now byte-identical.
- vectors.py had duplicate batch-117 defs (first copy bound EDX as eax) and repeated main() calls; removed (9652328).
- 0x8193CC and 0x6DED14 are both ported AND in absorbed.tsv (108 bytes double-counted by coverage.py's %). Not fixed yet.
- Span-record family (0x6B7714..0x6B79C4): init 0x80CA60(&rec), floats from byte-wrapped table indexes, submit(&rec, &t[i], &rec) cdecl, +0x1C word -> t[idxB]. 7930 passes &t[idxB]; 79C4 also writes float t[a+6..8] into result +0xC0/C4/C8.

## Batch log (this session)
- 118 a722138: 781C/78A0/7930/79C4 span records, 12 vectors. Suite 5657.
- 119 c49973f: 7AA8 float chop (TruncateToInt32), 7C5C tangent (real Sine/Cosine 0x82DCBC/0x82DDD8 run in emulator, ecx=angle), 7C9C bearing (fpatan*65536/TwoPiApprox, consts at 0x969900/0x9698F8), 7CEC slot query (0x68D5A8 gets FULL dword id), 7D18 slot bytes (0x68FB9C thiscall ret 0x10). 32 vectors. Suite 5658, cov 12.468%.

- 120 (7DCC/7DF0/7F04 lookups, 7 vectors).
- 121 46057bd: 801C descriptor record (ClearItem ported, record bytes 0x19..0x1B never written), 80AC cell store, 810C slot/system dword pair (pointers as uint + readDword; p=0 faults so untested). 8 vectors. Suite 5660, cov 12.479%.
- 122 0541e77: 7FB4 descriptor->slot (68EE54/5D2A5C/68EC44/68F3CC delegates), 8280 slot word pair (7BA980 thiscall on slot, movsx ax), 8328 D2/3 pair record, 8360 system item match. 13 vectors. Suite 5661, cov 12.488%.
- 123 cee854b: 863C area effect (consts 0x96993C=20.0, 0x969938=14.0; extents = c*14+20, d*20+14 int-wrapped), 8740 handle select (entity ptrs 0xAAD720, range 0xAAE168/16C, mode 0xAAFDB8). 11 vectors. Suite 5662, cov 12.498%.
- 124: 8834 table area effect (create 0x73CBA0 gets &table[cell6]), 8B48/8B70 arg pushes (count 0xA954C8, cells 0xA954CC hold addresses; bases 0xA954B0/0xA954AC), 8BD4 check store (0x616A64). 9 vectors.
- 125: 8C44 record copy (0x77E2E0 fills 15 dwords), 8D48 descriptor state (0x5D29E4), 8D98 preset selector = 0x6B4994 over identity table 0x969820. 11 vectors.
- 126: 8EEC (also saves words to 0xA95504/08), 8FA4, 9018 (byte 1 never written; test ignores it) records -> 0x8003E0. 6 vectors.
- 127: 90B8 (bytes 10-11 unset), 9104 short records -> 0x8003E0; 915C slot status (clears pending item 0xA95598, zero 0xA955AC; 0x7BA980 thiscall) -> 0x800518. 7 vectors.
- 128: 920C D8/9 record, 9294/932C DA/0B records (flag 0/1, shared SubmitFlaggedCellRecord helper), 93C4 store to 0x9F766C. 8 vectors.
- 129: 941C E0/4 slot record; new ScriptTextCommands.cs: 94CC append at text cursor 0xA95510 (real wcslen/wcscpy run in Unicorn), 94A0 name/'Error Name', 94F4 job/'Error Job', 9524 "%02d:%02d"(1,12), 9550 "%s %s" cut to 63. Real swprintf 0x857E29 can't run (CRT TLS/locale) -> fixture stubs it to record fmt+args; tests check the format contract. 12 vectors.

- 130 95aed9d: 9590 title (%s cut 63), 95C8 pending item name (0x5D2AAC thiscall), 95F8/9608 stored strings 0xA95540/60, 9618 system name +0x2880 or 'Error', 9640/9670 'ERROR' on empty (wcscmp), 96A4 notify (0x6163A0 then 0x616A2C(word target)). 15 vectors. Suite 5669, cov 12.556%.
- 131 b077936: 96C4 scales, 96E4/96F8/9870/987C/98E4/990C/9924/9BC0 global stores, 9720 range flags (real 0x78EA50), 993C target refresh, 9A54 language names (0x78E574 stubbed; lang 0xA9CD44), 9B44/9B84 0x75 records (bytes 2-3 unset). 28 vectors. Suite 5670, cov 12.573%.

- 132 112d92e: new Quests/QuestFileLoader.cs: 9C0C dispatch on 0xA955E0 (1 bin file,2 stored buf,3 0x6CF5C0 buf,4 dat buf,5 dat file), 9CC4 .dat load, 9FC8/BA2F8 .bin load + entity numbering (ids from 0x100; tables hashed SHA-256 in fixture), BA3E8. Stubs placed on a code page with push/ret jumps (7BA3CC/7BA3EC are 0x20 apart). 16 vectors. Suite 5671, cov 12.588%.

- 133 633e2ab: BA080 .bin parse (IQuestBinSink; flag 0 scans first type 1/2/3 chunk per floor, zeroes word +2 of 0x44/0x48 records; flag 1..2 archive 0x80BF28 -> args info[0..2] because a nullsub push shifts the stack). 3 vectors.
- 134 44b67d3: BA40C SetChunkFlag, BA514/BA4F0 DualChildObject destructors (vtable 0xB3AB38, fs_base for SEH), BA59C record flag. 17 vectors. Suite 5673, cov 12.608%.

- 135 85b6671: BA5B4 DualChildObject.Construct, BAD94 scales, BB0AC no-op trace, BB0C0 flag clear, new Quests/QuestFlags.cs (BB0D8 save via memcpy 0x86B6B8: set 0xAE7F00=1 for its rep movsb path; BB100/BB1A8 send in scene mode 11 else BB130/BB1D8 local; BB254 get). 161 vectors. Suite 5675, cov 12.628%.

- 136 db0433b: QuestFlags for explicit player (BB320/BB3D8 reg args eax=player edx=index, BB318/BB3D0 stack entries fall through), BB450 get, BB2DC/BB394 send 0x6B9B84(word idx, 0/1, player) in mode 11, BB518 reset list 0x96A0CC, BB4D8 save to record 0 unless 0x6DC358()==1 (0xA95624 -> 0x6CC6CC), BB7E4 clear. 192 vectors. Suite 5676, cov 12.642%.

- 137 45fc52f: BB55C copy listed flags (zero-terminated table 0x969C60, ranges in QuestFlags.CopyIndexes) from arg bitsets for all 4 players, BB780 load from system record (word of 0x4D30CC(0)) when 0x6DC358()==1 (calls mid-entry 0x6BB759 of ported BB754), BB79C reset list + load. 12 vectors.

- 138 aa46143: new Game/ResourceHolders.cs (IResourceHolderHost): dtors BB820/BB8D0/BB944/BB9FC/BBAB8/BBB6C (vtables 0xB3AED8..0xB3AF28, release 0x7127B0 thiscall, base 0x8171E8, 0x791748(1), globals 0xA95AA0/A4/A8) + deleting forms BB7FC/BB8AC/BB920/BB9D8/BBA94/BBB48. 21 vectors.

- 139 a307ad7: BBC24 quest script holder ctor (thiscall parent,name,mode,kind ret 0x10; mode 0 cd QUEST/.., sets 0xA95AA8, ends 0x6BD7D8; mode 1 sets 0xA95AA4; kind 0 5B9328/5B9910, kind 1 5B9FE4/5B9EC4; buf size+0x400 via 82E940; parse 6B9980(buf, this+0x24); other kind tests a stale register: caller ebx in mode 0, ecx left by 8193CC in mode 1). 18 vectors.

- 140 93f53d2: BBE4C factory on 0xA955E0 (1/5 file ctor BC160 with name 0xA95604; 2/4 memory ctor BC08C with [0xA96178],[0xA96170]; 3 with 6CF5B0()/6CF5B8(); alloc 0x5CABA4(0x1A8), parent [0xACA388]); BC08C memcpy size+0x400; both set +0x1A4=0 only on success; BC23C release 0xA95AA4. memcpy stubbed in fixture. 19 vectors.

- 141 a9056ba: new Core/INativeMemory (tests: RegionMemory helper in GameplayBatch75GoldenTests), Quests/QuestScriptState (BC260/278 holder registers +0x2C, BC290 script data or 0x96A348, BC2D4 memset 0x400, BC710 wcsncpy 8 to 0xA95A8C, BD514/BC72C/BC734/BC750 floor slots 0xA95880), Game/NativeObjectTree (BCA2C kind, BC9DC/BC9D8 mark children of kind [0x9CEA28]), ResourceHolders BC630/654/66C (+0xA0/+0x1C control, word +0x84 bit 1, 0x7365F4). 49 vectors.

- 142 4e62faa: new Quests/QuestScriptThreads (vtable 0xB3AEE8, size 0x198): BC800 ctor (thiscall holder,label ret 8; kind [0x9CEA28] at +4; copies 0x178 bytes holder+0x24 -> +0x1C; +0x3C = labels[label] via copied +0x20; -1 marks dead), BC76C/BC86C (attach 0x8172D4 to [0xACA384])/BC920 (label from floor slots[[0xAAFCA0]]). 17 vectors.

- 143 bd99189: QuestScriptThreads BCE9C shared ctor (base parent 0, vtable 0xB3AEF8, kind [0x9CEA2C], no dead check, sets [0xA95AA0]) + BCDEC factory (attaches 0x8172D4 even when alloc fails, ecx 0); QuestScriptState BD288/BD4D4 selected record (0xA95A84/88; 0x793050 or 0x8F8818), BD4F4 scales 1/8/1.5, BD7D8 clear 0xA958E0 0x198; ResourceHolders C0084 (+0x34), DAED4 (vtable 0xB3CB28, +0x40C), DAF34, BD7F0 (+0x494), BD838/BD814 (0xB3B010), BD8D0/BD8AC/BD9C0 thunk (0xB3B020/0xB3B030, bufs +0x468/46C, 0xA95D3C=0). 30 vectors. Suite 5683, cov 12.756%.

- 144 11489a7: ResourceHolders DAEFC sub-object ctor (vtable 0xB3CB28, clears +4..+0x40C), BE070 render object ctor (thiscall parent ret 4; kind [0x9CEAB0]; "dummy.dat" at +0x434 from 0x96B75C; +0x454=1, +0x474=0x78; sets [0xA95D3C]), BDFF4 factory (returns existing [0xA95D3C], else alloc 0x480 under [0xACA384]). New IRenderObjectHost. 5 vectors.

- 145 c8dc649: new Game/QuestWindows.cs (IQuestWindowHost: 8193CC base, 5CABA4 alloc, 78EBA4 box ctor thiscall 5 args ret 0x14, 73EC50 text, 78ED84/779DF0/78EDB8/78EE74 box, 791748, 735708 label, 7930DC msg, 735C90 ret 0xC, 7361D0 pos floats, 736458). BCF6C 0xB3AF08 window holder ctor (box +0x1C, label +0x20, word +0x84 |= 0x80; label 0 faults) + BCEF8 factory. vectors.py helpers quest_window_logger/stubs/calls (32-byte log, 6 args) reusable for BD31C. 4 vectors.

- 146 b74a2be: QuestWindows BD31C 0xB3AF28 quest name window ctor (panel +0xA0 via 735874/736138(104), label +0x9C with swprintf 857E29 at +0x1C "%s %s" 0x92C4F8 or "%s" 0x92C4CC of 0xA95A8C and 6BD4D4 text, word +0x9A = 0, pos (442,64); button +0xA4 via 73A888(text,&{332,80}) + 73AE38(msg 0x48, 0x81)) + BD2A4 factory (0xA8). swprintf stays a host contract (FormatText). 5 vectors.

- 147 84095b1: QuestWindows BD0F8 quest list window (alloc 0x24 + inlined 0xB3AF18 ctor, kind [0x9CEA34]; [0xA95A88] = [0xAAFDB8] ? 0x9CE9A0 : 0x9CE920; list label +0x1C (735708 flags 0x19) lines 735C90(793050(id), 6, i) until id -1; (216,144), 736530, 712624(39000), 791748(0); button +0x20 msg 0x46). 4 vectors.

- 148 45e467c: new Game/QuestRenderState.cs: BE160 release (7127B0 [0xA95D4C]; 82E960 buffers at +0x48 of 0x4C blocks 0xA95CE0/C80/C20/BC0; zero D64..D6C; 7836B0(1,1)), BE758 same + zero D54..D60 and all four blocks, BE720 finish (byte [0xAAFC88]=1, [0xAAB26C] word+8 &= ~0x10, BE758, this word+8 |= 1), BE2BC block CRC-32 (copy via 82E940, stored dword +4 zeroed, reflected 0xEDB88320). INativeMemory gained WriteByte. 10 vectors.

- 149 55e9607: ResourceHolders BD574 language script holder (column = 7A61A4()==10 ? 0 : 1 into 0x96A180[807AC0()*8]; -1 skips; names 0x9CE4E0 if [0x9F9860]==1 && [0xA9CD68]==3 else 0x9CE700, + [0xA9CD44]*0x44 + entry*4; inlined 0xB3AED8 ctor under [0xACA360], +0x1A4 = 1; size<0 marks dead; else 82E940(size+0x400), 5B9910, [0xA95AA4] = obj, 6B9980). 8 vectors.

- 150 8d7b218: QuestWindows BC68C name entry (thiscall on holder, box +0x1C: 78ED14 has input, 78ED4C take text, 858C4D compare with 0x8F8818 -> free 857E98 then clear 78ED2C; 813F0C rejected -> clear then free; else 6BC710 (eax=text) store short name, free, return 1). New IQuestNameEntryHost. 5 vectors.

- **Batch 151 (29ab1e0):** `Game/QuestBlockCipher.cs` + `IQuestBlockCipherHost`. Encode 0x6BDE7C (seed at +0 from 763498, inverted CRC-32 at +4 with +4 zeroed, then stream/mix/encrypt via cipher 0xA95AC0 keyed by seed, [A95D44], [A95D48]) and Decode 0x6BE204 (reverse; CRC unchecked). Fixture 006BDE7C_family.json (6). Suite 5691, coverage 12.845%.

- **Batch 152:** `QuestRenderState.ReceiveChunk` 0x6BDCEC + `IQuestDataReceiveHost` (strncmp 16 on block names, memcpy to buffer+idx<<10, total D64 / expected D68 progress, short chunk sets D60/D5C/D58/D54; mode byte D50: 0 needs D60+D5C, 1 adds D58 -> release D4C + 6BDFF4; 2 needs D54 + handle -> release). Fixture 006BDCEC_family.json (13).

- **Batch 153:** `QuestRenderState.BeginFile` 0x6BD9C8 + `IQuestFileHeaderHost`; INativeMemory gained ReadByte. Opens the notice (text 0x31 at 444,84; msg 0x3E flags 0x81) when D4C empty and zeroes D64/D68; header: mode byte +0x2A -> D50, event {+0x50, 0x5345000C}, ext after strtok picks dat/bin/pvr/gba block (name +0x2C, title +8 0x22, size +0x3C, alloc; tag +0x40 for dat/bin; memset for dat/bin/pvr). Fixture runs real strtok with _getptd 0x85C583 stubbed to a scratch ptd. 006BD9C8_family.json (11).

- **Batch 154:** new `Game/QuestBoard.cs` (board object state at +0x49C; Restart 0x6BFDD4 -> 2, CloseToList 0x6BF22C -> 0xB, CloseLabel 0x6BEF48 -> 0xE, both clear [AAB3AC]; 6DC358 BuildMode is const 0 so the close paths always run) + `ResourceHolders.ConstructAttachedHandleObject` 0x6BFA44. Fixture 006BFA44_family.json (9). Remaining small board steps: 6BE90C, 6BFE60, 6BFEB8, 6BFFC3, 6BFE24, then 6BEC38/6BEFB8/6BF270 (171-183), 6BE968/6BEA90/6BEB64.

- **Batch 155:** `Game/AttachedHandleSteps.cs` + `IAttachedHandleStepHost`: Run 0x6BFE24 (step +0x24: 0->6C0B88, 1->6BFF28, 2->CheckSave, 3->6C0B30, 4->Confirm), Confirm 0x6BFE60, CheckSave 0x6BFEB8 (82C204 + BuildMode; msgs (0xC,0x6C)/(0xC,0x6B)), ReleaseSecondHandle 0x6BFFC3 (fragment; fixture enters with edi=obj and stack [0xFFFFFFFF] for its pop edi). Fixture 006BFE24_family.json (18). Next: 6BFF28 (step 1, contains 6BFFC3), 6C0B30, 6C0B88, then 6BE90C and the 0x49C board steps.

- **Batch 156:** `AttachedHandleSteps.Open` 0x6C0B88 (notice text 0x31 at 444,84 into +0x34, message (+0x2C,+0x30) flags 0x81; panel text 0x2D via 735874 into +0x38; step 1) and `Cancel` 0x6C0B30 (Confirm with callback +0x20); host gained GetText/CreateNotice/CreatePanel. Run still dispatches steps 0/3 through the host. 6BFF28 is not in functions.tsv. Fixture 006C0B30_family.json (10).

- **Batch 157:** `QuestBoard` SaveSystem 0x6BEC38 (name 0x96BFA0 "PSO______099", size +0x46C, state 0x10), SaveNamed 0x6BEFB8 (name this+0x47D, +0x468, 0xD), SaveSlot 0x6BF270 (name this+0x470, +0x464, 0xA, then [A95D6C]=1), AwaitDismiss 0x6BE90C (confirm/cancel masks A0F674/678 -> 79AC9C, state 0x15) + `IQuestBoardStepHost`. Save marks [AAB3AC]=1, clears it on non-zero 828928 result; success opens the +0x1C sub-object notice (6DBCF0 text 0x31 at 444,84 into +0x494) and sets message 0xC (6DB5D4 flags 0x81). Fixture 006BEC38_family.json (15). Next: 6BFB4C (645).

- **Batch 158:** `QuestBoard.FinishDelete` 0x6BEB64 (free +0x460, release label, msg 0x41, state 0x13, [AAB3AC]=0) and `AcknowledgeNotice` 0x6BEA90 (waits on 6DB7B8 when +0x494 set; confirm/cancel -> msg (0x2A,1), state 4); shared private ShowNotice/ReleaseLabel; IQuestBoardStepHost gained FreeBuffer/RefreshChild/IsNoticeIdle/GetMessage. Fixture 006BEB64_family.json (9). Suite 5698, coverage ~12.91%.

- **Batch 159:** `QuestBoard.PromptConfirmOrCancel` 0x6BE968 ([A95D6C]=0; confirm -> msg (0x2A,1) state 4, then cancel -> msg 0x42 state 0x14) and `AnswerPrompt` 0x6BF4EC (dialog +0x490 word +0x84: bit1 -> 7365F4 selection 0 = release, state 7; 1 = accept; else bit2 accepts; accept = release dialog + label, msg (0x2A,1), state 4). Host gained GetSelection/ReleaseHandle. Fixture 006BE968_family.json (14).

- **Batch 160:** `QuestBoard.LoadNamed` 0x6BF068 (size +0x468, record 0xA95D00, state 0xC) and `LoadSlot` 0x6BF328 (size +0x464, record 0xA95CA0, state 9). Negative handle +0x45C returns; size <= 0 or failed alloc (82E940, size<<14) -> 0x11; builds a 0x60 record (strncpy 0x12 from 0x9CEAB4, 0x22 from record, 16 bytes 0xA95E4C, words 1 at +4C/+4E/+54, record+0x28 at +58, +0x24 at +5C), 82C34C load; 0xFFFFFF00 -> 0x11, else a differing size is stored. 61CDB0 is a nullsub. New IQuestBoardLoadHost. Fixture 006BF068_family.json (16).

- **Batch 161:** `QuestBoard.LoadSystem` 0x6BECE4: mode byte 0xA95D50 != 1 -> notice message 0x41, state 0x13; else handle < 0 or [0xA95C64] <= 0 -> 0x11; then the shared load body (record 0xA95C40, size +0x46C, state 0xF). Takes both the step host (notice) and the load host. Fixture 006BECE4_family.json (11).

- **Batch 162:** `QuestBoard.ShowOpeningNotice` 0x6BFB4C: only with no notice at +0x494; text by kind +0x4A0 (0 -> msg (0x2A,0), 1 -> text 0x45, 2 -> text 0x60, 3/4/5 -> msg (0x2A,2/3/4), else nothing), then opens the notice. Fixture 006BFB4C_family.json (9).

- **Batch 163:** `QuestBoard.CheckSpace` 0x6BF6B8 (SEH frame; fixture needs fs_base): unsupported handle 0 -> cancel mask -> msg (0x2A,1) state 4; FreeBlocks(0,0): 0xFFFFFF03 -> alloc 0x3C (5CABA4), ConstructAttachedHandleObject(parent this, value 0, kind [9CEAAC]), +1C/+20 = 0x6BFE10, state 0x16 (null alloc faults in the original; C# throws); -255/-1 -> nothing; < [+0x430] -> text 0x45 state 0x12; BuildMode < 0x1000 && FreeSlots >= [+0x498] -> release +0x490, panel(text 0x2D), text 0x40, state 6; else text 0x60 state 0x12. Host IQuestBoardCheckHost (step + render-object host + IsHandleSupported/FreeBlocks/FreeSlots/CreatePanel); 3 vectors run the real probes. Also `SaveFileCheck.FreeBlocks` 0x82C22C (status, skip -> 0, else 0x30D40000/0x4000 = 50000), `DeviceFreeBytes` 0x844D38, `SystemSave.FreeSlots` 0x8002F0 (0x1000). SaveFileCheckTests joined the "Game state" collection (shared LastStatus). Fixtures 006BF6B8 (13), 0082C22C (8).

- **Batch 164:** `QuestBoard.ConfirmOrBack` 0x6BFA90: pad read once; confirm -> state 5; else cancel -> text 0x42 notice, state 0x14. Fixture 006BFA90_family.json (4). Next: the 6C0xxx object (state +0x42C, notice +0x47C): 6C0A00 notice helper, 6C06CC, 6C0714, 6C06E0, 6C076C, 6C02E8..; then 6C0C08/6C0CC8/6C0D58, 6BD7F0, 6BE720 and the 6BE3B8 dispatcher.

- **Batch 165:** `QuestBoard.ReturnToMenu` 0x6C0C08 (free +0x460, release label, msg (0x2A,1), state 4, [A95D6C]=0), `Resume` 0x6C0CC8 ([AAFC88]=0, word +8 of [AAB26C] |= 0x10, state 4, msg (0x2A,1)), `MeasureSaves` 0x6C0D58 (clears +430/464/468/46C/498; records A95D00->+468, A95CA0->+464, A95C40->+46C when word +0x24 > 0, via 82C378(1,0,n); 0xFFFFFF00 -> 0x15; total > 0 -> 1 else 0x15; measure is a delegate, 2 vectors run it for real). `SaveFileCheck.FileBlocks` 0x82C378 (returns size) and `FileBlocksWithHeader` 0x82C380 (size+header). Fixtures 006C0C08 (14), 0082C22C now 12.

- **Batch 166 (bb5b33d)** `QuestBoard.Update` [0x6BE3B8], the board's per-frame step. Prelude (skipped in states 0/0x15/0x16 or while 0xAAB1F4 is set) rebuilds the supported-handle mask at +0x434 from 82C204(0..7); a change stores +0x438 and moves to 0x12 (with notice text 0xB, clearing A95D6C) or 1. State 4 ORs/ANDs dialog word +8 with 4 by the hold flag; state 7 scans PSO______0NN pairs (n=4,6,..94) with 82C198 for two -251 results, writing names at +0x470/+0x47D and state 8, else 0x11. Others go through the 0x96B600 jump table (IQuestBoardDispatchHost.RunStep). Fixture note: 29 stubs need a 0x100 stride (0x80 let the check stub run into the next), and a long call log needs scratch of 0x2000 at 0x40140000. Suite 5707, coverage 13.033%.

- **Batch 167 (c2253a5)** New `Game/BufferedSave.cs` for the 0x480-byte buffered save object at [A95D3C] (state +0x42C, next state +0x430, name +0x434, handle +0x454, needed slots +0x460, needed blocks +0x464, notice +0x47C). Ported Step 0x6C009C (member table 0x9CEA40, 11 entries, no this-adjust), NeededBlocks 0x6C00B4, NeededSlots 0x6C00C8, MissingBlocks 0x6C00DC, MeasureSave 0x6C0114 (writes A95D38; also scribbles 0x5345000C into its caller's 4th arg slot), CheckSpace 0x6C0978 (3 probe==0, 2 needed>free, 0 build<0x1000 && slots>=+0x460, else 1; reads the needed blocks from the live global, not this), ShowNotice 0x6C0A00 (opens at (400,220) with a stack "text" whose first byte is 0, i.e. empty), MoveToClose 0x6C0A68, plus SaveFileCheck.Probe 0x82C15C (always stores and returns -251). Host: IBufferedSaveHost. Remaining here: 6C0A74 (state 0, needs 6C0830), 6C0168/6C040C, 6C02E8/6C0364/6C058C/6C05F0/6C0668, 6C06CC/6C06E0/6C0714, 6C076C. Suite 5708, coverage 13.043%.

- **Batch 168 (3c1d733)** BufferedSave: WriteSlot 0x6C02E8 (AAB3AC=1; 78280C(device 7827EC(0), record A95CA0, name +0x434, buffer +0x468, size +0x458); non-zero clears AAB3AC, zero shows (0x2A,9), countdown +0x474=0x78, state 3, A95D6C=1), WriteSystem 0x6C058C (record A95C40, name 0x96BFA0 "PSO______099", size +0x45C; zero → countdown, state 6, A95D6C=1, no message), Finish 0x6C0668, Dismiss 0x6C06CC (state 7), AwaitNotice 0x6C06E0, IsAdvancePressed 0x6C0714 (masks A0F674 then A0F698, ActivePad read twice). Host IBufferedSaveStepHost. Still open: 6C0830 (build the save buffer), 6C0A74, 6C0168/6C040C, 6C0364/6C05F0, 6C076C. Suite 5709, coverage 13.053%.

- **Batch 169 (adb8cc3)** BufferedSave.BuildBuffer 0x6C0830 (alloc 82E940 unchecked; 0x18 header +8/+0xC aligned sizes, +0x10/+0x14 sizes; parts from A95D24/A95D28 and A95CC4/A95CC8; both cipher keys = BuildMode (called twice when 0); encode via 0x6BDE84 = QuestBlockCipher.Encode past its stack loads, eax=buffer edx=size; +0x470 size, +0x458 blocks, +0x460 slots, strncpy name from A95C90 (0x20, +0x453 cleared), +0x45C system blocks when [A95C64]>0; +0x464 = (458<<14)+(45C<<14)) and Start 0x6C0A74 (state 0: AAB26C word |=0x10, build, CheckSpace → 0 state 1; 1/2 msg (0x2A,6/7), state 0xB next 0xA; 3 msg (0x2A,8) state 0xC). Fixture: real memcpy 86B6B8 needs [AE7F00] mapped (0 = no SSE2) and fs_base; the A95C40 block is .bss so start it zeroed (read() can't). Remaining: 6C0168/6C040C, 6C0364/6C05F0, 6C076C.

- **Batch 170 (6e542a2)** BufferedSave.SubmitSlot 0x6C0168 / SubmitSystem 0x6C040C (shared Submit: BuildMode gate, free +0x468, Allocate(blocks<<14) from +0x458/+0x45C, failed alloc returns with state unchanged; 0x60-byte request like QuestBoard.LoadBody with name 0xA95CA0/0xA95C40, data/size +0x46C/+0x470 or [A95C68]/[A95C64]; 82C34C result 0xFFFFFF00 → state 9, else 2/5), FinishSlot 0x6C0364 and FinishSystem 0x6C05F0 (countdown +0x474 dec while >0; free buffers; slot: +0x45C>0 → state 4 else msg (0x2A,5) state 0xB/next 0xA; system always the message; both clear AAB3AC). Remaining in this object: 6C076C only.

- Batch 171 (83fa74f): BufferedSave.AwaitPrompt 0x6C076C (panel at +0x478, word +0x84 bit 2 = answered, bit 4 = cancel; host IBufferedSavePromptHost) and the new QuestFlagEditor (vtable 0xB3B068: Construct 0x6C1004, Destroy 0x6C0FB4, DeletingDestroy 0x6C0F90, Toggle 0x6C12A8 with IQuestFlagEditorHost stubbing 0x6BB254/0x6BB100/0x6BB1A8). Fixture 006C1004 (21). Next in the cluster: 0x6C1070 input step (565 bytes, pad masks A0F684/A0F688/A0F664/A0F668, calls 0x7C1100), 0x6C1304 draw (Get per flag + no-op print 0x61CDB0), 0x6C1044 update, then 0x6C1408/0x6C142C/0x6C1434 (vtable 0xB3B08C).

- Batch 172 (bb35d6a): QuestFlagEditor.Navigate 0x6C1070 (row keys A0F684/A0F688, column A0F664/A0F668 with hold-repeat counter +0x4C > 15, pages A0F66C/A0F670 by 25, wrap by last-row length +0x48 or 75), Draw 0x6C1304 (Get per flag of the row; prints go to no-op 0x61CDB0 left unstubbed), Update 0x6C1044 (pad passes 0x7C0424/0x7BECD4/0x7C0368 via host). Fixture 006C1070 (31).

- Batch 173 (71ee6c1): LoadedFile (vtable 0xB3B08C), 19 functions 0x6C1408-0x6C1698: Load 0x6C144C (size 0x5BBE24, alloc 0x8581C5, read 0x5BB880, free 0x857E98 via ILoadedFileHost; errors at +0x1C), big-endian header readers 0x6C1644/50/5C/98 over 0x6C1664, name copy 0x6C158C done in C# (strncpy 0x858900 runs real in the oracle). Fixture 006C144C (32).

- Batch 174 (963621a): Save/CharacterSlots (managed globals model like CharacterSaveLoad): ClearUnitEquipFlags 0x6C1A08, SystemChunkAddress 0x6C1A5C, SaveTime 0x6C1A70, IsSlotUsed 0x6C1BA4, SystemWord4 0x6C1EDC, NextSystemSerial 0x6C1EEC; SaveChecksum.Crc32 0x6C1E34. Test imports PsoBB.Save and restores the globals. Fixture 006C1A08 (22). Skipped for now: 0x6C1A80/0x6C1ADC (slot select/apply; call 0x6BB754/0x6AB1B4/0x6C7754 whose managed ports take different shapes).

- Batch 175 (26595c7): CharacterSlots IncrementSaveCount 0x6C26E4, Seal 0x6C26FC (CRC over 0xBAA4 bytes), SystemHalf27C0..29B2 0x6C4344-0x6C43E4, AddItem 0x6C43F8, AddInventoryItem 0x6C4414. vectors.py: execute/run gained count= (default 1000000, unchanged); emu_start silently stops at the budget without error, so long loops (the seal: ~1.4M instructions) need count=5000000. Fixture 006C26E4 (29) stores changed-byte lists; the test rebuilds the patterns.

- Batch 176 (ab5b766): CharacterSaveCodec.CompareChunks 0x6C2614 (register body of 0x6C2608: eax/edx chunks, ecx image, 4th stack word existing image). CharacterSlots: LoadSlotInfo 0x6C44D0 (info globals 0xA95E30..3C as offsets into LoadBuffer), ResetFloats 0x6C452C (0xA95D9C..A4 = 1, 8, 1.5), Release{Read,Guild,System}Buffer 0x6C42D8/42FC/4320 (0x82E960 absorbed), SaveSystemBlock 0x6C29A0 (pump 0x6FFA24 callback), SealSystemBlock 0x6C29C8 (CRC of 0xAF0 bytes into +0, then write 0x6C2A7C callback). Fixture 006C44D0 (38). Still deferred: 0x6C4248 shutdown (0x6C16A4/0x6C1780 dtors), 0x6C267C (time via 0x83AD44), 0x6C27A4/0x6C2A7C writers (0x82C34C), 0x6C28B0/0x6C2944 loads.

- Batch 177 (ac59942): CharacterSlots Allocate{System,Guild,Read}Buffer 0x6C7950/7988/79C0 (pages<<14, zeroed; 0x82E940/0x86B688 absorbed), ClearGuildBlock 0x6C78A0 (0xD590 bytes via 0x86B5CC zero-fill), ClearCharacterBuffers 0x6C79F8, ResetIndexTable 0x6C7A38. New Save/SaveBufferObject.cs (vtable 0xB3B708): ReleaseBuffer 0x6C7ADC, Destroy 0x6C7A80, DeletingDestroy 0x6C7A5C. Fixture 006C7950 (24).

- Batch 178 (6b4d35a): new Save/SaveTask.cs (state +0x2C, box +0x30, panel +0x34, watched +0x38, timer +0x3C; Flags global 0xA95E88) with ISaveTaskHost: ReleasePanel 0x6C7C88, ReleaseMessageBox 0x6C7CAC, ShowSecondChoice 0x6C7E58, ReportFailure 0x6C7BE0, WaitWatched 0x6C7AF8, WriteCharacter 0x6C7B5C, LoadCharacter 0x6C7E98, LoadGuild 0x6C7FF0, QuerySystem 0x6C80A0, LoadSystem 0x6C80D4. ShowChoices is the 0x6C7C34 body but carries no [Original]: SaveGameScene.CreateMenu already claims 0x6C7C34 (ship.sh rejects duplicates). Dispatch table 0x9CEBE0: 0 6C8658, 1 6C7AF8, 2 6C7B5C, 3 6C7CD0, 4 6C7E98, 5 6C7EE4, 6 6C7F7C, 7 6C7FF0, 8 6C8024, 9 6C80A0, 10 6C80D4, 11 6C80FC, 12-16 6C8614, 17 6C8598; dispatcher 0x6C8180 waits for the rest. Fixture 006C7AF8 (38).
  GOTCHA: when listing unported functions, grep `Original\(0x[0-9A-Fa-f]+` (no closing paren): attributes with a name string, like [Original(0x006C81A0, "...")], were missed by the old filter.

- Batch 179 (f043fb6): SaveTask Start 0x6C8658 (state 0; ISaveTaskHost.CreateWatched 0x77EAEC), WaitCharacterLoad 0x6C7EE4 (5), CheckGuildSpace 0x6C7F7C (6), WaitGuildLoad 0x6C8024 (8), WaitSystemLoad 0x6C80FC (11), AwaitChoice 0x6C8614 (12-16; host SelectedValue 0x7365F4). Waits call the managed SaveFileCheck.IsHandleSupported/Status/FreeBlocks and SystemSave.BuildMode directly (the emulator runs the real ones); 0x7083D4 (constant 1, result unused) is not called. Fixture 006C8614 (31). Left for the dispatcher 0x6C8180: states 3 (0x6C7CD0, 392 bytes) and 17 (0x6C8598, allocates via 0x5CABA4 and constructs 0x788938).

### Batch 180 (0aa65e9) — save entry table
- New `Save/SaveEntryTable.cs`: 21×0x14 table at A95E9C (Entries), Count A95EA0, write-only words A95E98/A95EA4. Allocate 0x6C87E8, Release 0x6C8674, CopyEntry 0x6C8690, ClearEntryId 0x6C86C4 (index 0..20, +0x10 → -1), ClearWordA95EA4 0x6C86EC, Load 0x6C86F8 (count > 21 does nothing; otherwise copies and sets Count, even for count <= 0).
- CharacterSlots.ResetFloatsA95E7C 0x6C829C / ResetFloatsA95E8C 0x6C87C8 (1, 8, 1.5).
- SaveBufferObject.AllocateLargeBuffer 0x6C82BC (0x14000) / ClearBuffer 0x6C82DC (Func<uint, Memory<byte>> resolve).
- Fixture 006C87E8_family.json (34), generator save_entry_table_vectors, stub idents 106 (0x8581C5) and 107 (0x857E98). Coverage 13.207%, suite 5721.
- Still open nearby: 0x6C82F4 (ctor using 82BC/82DC), 0x6C8408, 0x6C8598, 0x6C7CD0, 0x6C8808/0x6C882C, 0x6C8970 (200×0x18 scan via 0x5CA70C), 0x6C89B8, 0x6C89E0, 0x6C8ACC.

### Batch 181 (1364e79) — bank contents
- New `Game/BankContents.cs`: block at A95EE0 (count +0, meseta +4, 200×0x18 entries from +8; item 20 bytes, amount +0x14, in-use short +0x16), Checksum A95EE4, Awaiting A95EE8. InitializeEntry 0x6C8960, Contains 0x6C8970 (MatchItemDescriptor(item, entry) on in-use entries), ComputeChecksum 0x6C8AB4 (Crc32 of 8+count*0x18), Release 0x6C89B8, Receive 0x6C89E0 (packet +8 checksum, +0xC count, +0x10 meseta, items from +0x14; returns the stored checksum; the sprintf 0x858BF5 debug line is dropped).
- SaveChecksum.Crc32Length 0x7A61B4 (length <= 0 → 0).
- Fixture 006C89E0_family.json (29), generator bank_contents_vectors, stub ident 108 (0x858BF5). Coverage 13.218%, suite 5722.
- Next in the bank: 0x6C8ACC deposit (calls 0x77E4EC/0x77E57C, 0x5C9B04, 0x6C8CA8, 0x6C8DB4), 0x6C8CA8, 0x6C8DB4, 0x6C8DFC, 0x6CA0xx (A95EE4/E8 users).

### Batch 182 (63fec36) — bank entries
- BankContents: StoreItem 0x6C8CA8 (20-byte item, amount and in-use = 1), CopyItem 0x6C8DFC, SaveToRecord 0x6C8DB4 (copy 0x12C8 to SystemRecord+0x21C, Checksum = ComputeChecksum), CanStack 0x6DC1E4 (empty span = null), StackLimit 0x5D6430 (1 / 99 for 3/0x10 / 10).
- Fixture 006C8CA8_family.json (29), generator bank_entry_vectors.
- Deposit 0x6C8ACC still open: needs 0x77E4EC singleton + 0x77E57C (3-byte table lookup) and 0x5C9B04 (split entry into 0x5C9B08, canonicalises an item).

### Batch 183 (82b9965) — bank deposit
- New `Game/ItemKindTable.cs`: object at A9B434 (guard byte A9B430 bit 0, vtable B445B8, +4 table, +8 count). Construct 0x77E524(instance, mode): mode 0 → 0x9F80C0/0x50, 1 → 0x9F8280/0x26, 3 → 0x9F81C0/0x39, other → pointer 0 and count untouched. GetInstance 0x77E4EC (atexit 0x85909D dropped). Classify 0x77E57C: 2 when pointer/count is zero or an entry matches cat+sub (+byte 2 unless cat 2), else 0. Tables embedded as literals.
- InventoryLookup.BaseItem 0x5C9B04 / WriteBaseItem 0x5C9B08 (cleared item, cat and +0xC copied, sub 1/own/2/0).
- BankContents.Deposit 0x6C8ACC(item, amount): listed kinds stored as base item; stacking tools add to the first in-use 3-byte match or take the first free entry with that amount (count++, no save); otherwise count < 200 and first free entry (amount 1), count++, SaveToRecord.
- Fixture 006C8ACC_family.json (38), generator bank_deposit_vectors (stub idents 109 = 0x85909D, 110 = 0x6DC358).

### Batch 184 (ea97b13) — bank queries
- BankContents: PeekItem 0x6C8E50(index, item) and PeekItem 0x6C8F1C(index, item, ref amount) (index > 199 or unused → false; listed kinds → base item, amount 1), Compact 0x6C9100 (count untouched), Room 0x6C91A8 (match on bytes 0,1,2,4: StackLimit(entry) − signed amount; else count < 200 ? StackLimit(item) : 0), HasRoom 0x6C927C, Remove 0x6C9294 (first in-use 6-byte match → ClearItemBlockEntry + SaveToRecord; count untouched), ResetWindowWords 0x6C932C (A95ECC..A95EDC).
- Fixture 006C9100_family.json (45), generator bank_query_vectors.
- Open: 0x6C9008 (compact + sort 0x6DBEDC + send 0x800518 packet BD 04), bank window UI 0x6C9390–0x6CA3D4.

### Batch 185 (459d7c3), coverage 13.279%, suite 5726
- BankContents: ResetFloats 0x6CA068 (A95EC0..EC8), RequestContents 0x6CA088 (BB 02 + checksum, Awaiting=1), DepositMeseta 0x6C9C2C / WithdrawMeseta 0x6C9EAC (BD 04 packet, direction 0/1; withdraw fails with no send when meseta < amount), Allocate 0x6CA2A0.
- New Game/BankWindow.cs with IBankWindowHost (Ready vtbl+0x20, Confirmed 0x6DC988, Apply vtbl+0x14, Refresh 0x6DC7D4, Send 0x800518): WaitForContents 0x6CA22C, Open 0x6CA258, EnterState14 0x6C9FB4, Request 0x6CA240, Update 0x6CA0F0.
- Fixture 006CA088_family.json (25); test BankWindow_MatchesUnicornGolden.
- Still open in the bank: 0x6C9008 (compact+sort 0x6DBEDC+send), window UI 0x6C9390..0x6CA3D4, destructor 0x6C8808/0x6C882C.

### Batch 186 (8571678)
- BankContents.SortEntries 0x6DBEDC: exchange sort of 0x18-byte entries; mode 0/1/2 compares bytes 0..mode unsigned, other modes no-op. SortAndSend 0x6C9008 = Compact + SortEntries(count, 2) + BD 04 packet (amount 0, direction 2).
- Fixture 006DBEDC_family.json (19); test BankSort_MatchesUnicornGolden.

### Batch 187 (ecff05d), coverage 13.308%, suite 5728
- BankWindow.ConfirmDeposit 0x6C9B94 / ConfirmWithdrawal 0x6C9E14 with BankAmountDialog (+0x60 flags: 2 accepted, 4 cancelled; +0x70 amount) and IBankMesetaHost (0x7772BC take, 0x770D30 give, 0x73F040 show, 0x7127B0 release). Accepted: transfer, SaveToRecord, show meseta if display, Apply(0x46,1), state 3; cancelled: state 4 / 0xB. Withdraw ignores the WithdrawMeseta result.
- Fixture 006C9B94_family.json (16); test BankMesetaDialogs_MatchUnicornGolden.

### Two-session setup (from 2026-12-01)
- This session owns 0x00600000 and up; a second session ports below 0x00600000 upward from 0x00401000. Do not port below the line.
- The low session keeps its generators in src2/oracle/vectors_low.py (imported from vectors.py main()) and its tests in src2/PsoBB.Tests/LowRangeGoldenTests.cs. Don't edit those except to resolve a merge.
- build/ship.sh now fetches and merges origin/feature/csharp (no rebase, stash around it) before the regen, build, suite, coverage and PROGRESS.md, so every commit gates the merged tree.
- Batches are now 10-15 related functions; subagents draft disassembly/ports in parallel, this session alone writes, fixtures and ships.

### Batch 188 (69d81a1), coverage 13.360%, suite 5739 — first parallel batch, 38 functions
- Drafted by 5 helper subagents (brief: /tmp/claude-0/b188/BRIEF.md pattern; integrate with /tmp/claude-0/integrate.py <who> <batchdir>), lead integrates, regenerates, gates and ships.
- New: Game/HeaderVectorDefaults (12 CRT initializers 0x6001B0..0x6023E0 writing (1,8,1.5) to 0xA8E29C+12i), Game/TiltScaleSwitchObject, SpinnerObject, SpinnerPart, ToggleScaleObject (map-object vtable slots on base 0x5E959C), Game/ObjectStateSteps, Mathematics/TriangleGridClassifier, Game/KindMotionSetup (0x604EF8), Game/RectangleIntegerSnapshot (0x606A34), Enemy/EnemyModeSlots (0x60725C..0x607788), Enemy/MotionTestEntries (0x607DA8..0x6090C4, globals 0xA8E520.., 0xA9428C).
- vectors.py main() now has a marker comment '# newest generators are registered above this line'.

### Batch 189 (dcaddef), coverage 13.566%, suite 5747 — 84 functions, 6 helpers
- Enemy/: BodyModelEnemies (ebw/ecw/efsw), BodyModelObjects (efw/emw/eow + shared routines; EfswBodyObject.Model forwards to BodyModelEnemies.EfswModel), EowNpcBody/EtwNpcBody/NpcBodyB1FC40/SoutokuNpcBody/NpcBodyCommon (EowNpcBody.Model forwards to EowBodyObject.Model), SoutokuNpc/NpcG00/NpcG01/NpcBodyHost, StandardNpcObjects (A00/Hosa/Hosa2/D00), NpcD01/NpcKenkyu/NpcKenkyu2.
- Merged the low-range session's commit before shipping (ship.sh merge path works).
- Batch 190 helpers l..r cover 0x60C034..0x610580 (brief /tmp/claude-0/b190/BRIEF.md).

### Batch 190 (e5e7ab8, 13.959%, 5760 tests, 98 functions)
- 7 parallel helpers over 0x60C034-0x610580: NpcBase (vtable 0xB217A0, ctor 0x60C858/dtor 0x60C7E4), NpcKenkyuW (0xB213C0), NpcB215C0, NpcKenkyu2 ctor, ArchiveNpcs (Ebm/Ecm/Efsm), NpcEmBodies (Efm/Emm/Eom/Etm), NpcB0xNurseBodies, NpcH00/H01, BodyNpcObjects (BodyNpc, Momoka, I00), TownNpcObjects (I01, TownNpc), NpcBodyB22960 (draw slot 2 toggles bit 0 of 0xAF034C).
- NpcI00 and NpcB00 are split across files as static partial classes. Duplicate globals forward: EfsmNpcBody.Model -> NpcEfsm.Archive.
- 0x606C28/0x606190 (body base ctor/dtor) are stubbed in o/l fixtures; batch 191 ports them standalone.
- Batch 191 is drafting 0x600080-0x609100 with 8 helpers (s..z); 0x610604-0x611a60 is next after that.

### Batch 191 (2dd20a5, 14.845%, 5785 tests, 153 functions)
- 7 helpers over 0x600080-0x609100 (x, 0x6041DC-0x605C9C, was cut off by a container restart and rolls into batch 192).
- Map objects (Game/): MapObjects.cs (IMapObjectHost, MapObject), PopUpObject.cs (MapObjectGlobals: ObjectManager 0xACA36C, RenderPass 0xA8D84C are the only declarations; MapObject/MapObjectContext/TriggeredMapObjects forward to them), LinkedEffect/FoldingHinge/PointPair, SquashScale/SquashScaleEmitter/UniformScale (IScaleObjectHost), TriggeredMapObjects (RiseAndFall, EffectSwitch), Spinner/Toggle/TiltScale additions.
- CharacterModelObject (vtable 0xB1D800): cache, blend (sources read at data+8), ctor/dtor. 0x602C1C (2848 bytes) skipped.
- TalkNpcObject (0x606C28 ctor / 0x606190 dtor, update/draw/talk steps; 0x60648C talk state machine skipped), NpcE00/F00, NpcC01, ShopNpcBodies (Trunk/Kantei/Hakase), NpcBodyB1EAA0, MotionTestObject + MotionTestEntries inserts.
- NpcB1E000 (y, dtors) and NpcBodyB1E000 (z, ctor 0x607594) are two classes for the same vtable; merge later.
- z generator: 0x608FC0 runs for real under 0x608F9C so the fixture matches the C# call chain.

## PAUSED 2026-12-01 01:41 UTC (user out of usage)
- Last pushed: batch 191, commit 2dd20a5 on feature/csharp (14.845%, 5785 tests).
- Batch 192 was integrated and its 214 batch tests passed, but it was NOT committed or pushed (full gates not run). Saved to /mnt/project-files/psobb/paused/: batch192-tracked.patch (git diff of GameplayBatch75GoldenTests.cs and vectors.py against 2dd20a5) and batch192-untracked.tgz (new .cs files and Golden fixtures). To resume: on 2dd20a5, `git apply` the patch, untar the tgz at repo root, regenerate fixtures, run full gates, ship as Batch 192.
- Batch 192 open notes: same-vtable duplicates TaskObjectB252E0/B2530C/B25338 vs DarkFalzScenery/Birds/Tower, and FieldObjectB24DC0 vs BreakableTriggerObject (0xB24DC0).
- Batch 193 (0x616A64..0x61CD18, helpers h-n) was planned in /tmp/claude-0/b193 (container-local, may be lost); helpers were stopped mid-work, nothing usable. Re-plan from the unported lister at 0x616A64.

## Next target
- 0x6BA72C (750) + 6BAA1C/6BAB34/6BAC60/6BADB4 (object update?).
- then big 6BC2EC (836)/6BCA40 (938), 6BE3B8 dispatcher.

---

## Moreno.PSOBB low-range port (below 0x00600000) — handoff and agent guide

Second porting session. Owns every function below 0x00600000, marching up from 0x00401000. The other session owns
0x00600000 and up (its batches are numbered 117, 118, ...; ours are L1, L2, ...). Never port at or above 0x00600000.

## Environment (cloud container, rebuilt on reclaim)
- Repo /home/user/moreno.psobb, branch feature/csharp (PR #3). Push `git push origin HEAD:feature/csharp`.
- .NET 11.0.100: debs from packages.microsoft.com/debian/12 (dotnet-host, hostfxr, runtime, runtime-deps, sdk,
  targeting packs, aspnetcore runtime+targeting, apphost, netstandard 2.1) unpacked with dpkg-deb -x into /root/.dotnet.
  `export PATH=/root/.dotnet:$PATH DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1`.
- Venv: `python3.13 -m venv build/venv313 && build/venv313/bin/pip install unicorn capstone`. `UC_IGNORE_REG_BREAK=1`.
- Untracked helpers in build/ (recreate if lost): disasm.py (capstone dump of functions by hex address),
  missing.py LO HI (missing functions with sizes and callees), templates.py, lowtest.sh (regen low fixtures, build,
  run LowRange tests), ship_low.sh "Batch Ln: ..." files... (stash, merge origin, full regen restoring fixtures that
  aren't ours, build 0/0, full suite, coverage gate, progress_site.py --md, commit as Denveous, push, retry on reject).
- Commits: `git -c user.name=Denveous -c user.email=tward1189@proton.me -c commit.gpgsign=false`, no trailers, no
  Claude attribution, message describes the change. Merge only (no rebase/amend/force).

## Files we own
- src2/oracle/vectors_low.py: the harness + one generator function per batch, registered in its main().
  vectors.py main() calls it through one import line at the top.
- src2/PsoBB.Tests/LowRangeMachine.cs: LowRangeVector (INativeMemory over the fixture regions, call log, Replay),
  LowRangeCall (line builder), RecordingObjectHost (logs 8171E8/5C2F74/5CABA4/8193CC).
- src2/PsoBB.Tests/LowRangeGoldenTests*.cs: `partial class LowRangeGoldenTests`, one file per batch is fine.
- src2/PsoBB/Core/NativeObjects.cs: INativeObjectHost + Destroy/Delete/ReleaseChild helpers.
- Ports: files by subsystem (L1: Scenes/AdvertisementScreens.cs).

## The harness (vectors_low.py)
`scenario(read, entry, size, regions, stubs, ecx=, edx=, stack=[...], registers=, **extra)` runs one function and
returns a vector: entry, ecx, edx, stack, extras, eax, regions (address, hex before), after (address, hex after),
calls (one line per stub call). FS is always set up (fs:[0] sentinel region), so SEH frames just work.
- Regions are explicit: give every global, object and table the function reads or writes as (address, bytes).
  Use `read(address, n)` to copy real image data (rodata tables, strings) when the real values matter.
  Never rely on implicit image reads for memory the C# port also reads; the C# side only sees the regions.
- `Stub(ident, args=n, regs=("ecx","edx"), ret=value or [v1, v2, ...], pop=N, deref=[...], stores=[(addr, dword)])`
  is patched over the callee at address `ident` (a jmp). It logs ident, the chosen registers, n stack args, and
  deref bytes; returns ret (successive values per call); `pop` for `ret N` callees (thiscall/stdcall with args);
  stores dwords before returning (to emulate callee side effects).
  deref sources: arg index, "ecx", "edx", or (source, inner, skip): pointer = dword at source+inner (inner None =
  source itself) plus skip.
- A logged dword pointing into the machine stack prints as `stack` (C# records live elsewhere).
- Line format: `%08x ident` then ` ecx=%08x`, ` edx=%08x`, ` %08x` per arg, ` +hex` per deref (`+null` if pointer 0).
- If the function calls another function ported in the SAME batch, prefer letting the real one run (don't stub it)
  and have the C# port call the C# port, so the logged calls match.

## The C# side
- Ports take `uint instance` (native pointer), `INativeMemory memory` for objects/globals, and a host interface for
  callees (one method per callee, docstring `0xADDR: what it does (calling convention)`). Derive the host from
  `INativeObjectHost` when the base dtor/free/alloc/base ctor are used. Use NativeObjects.Destroy/Delete for the
  standard destructor shapes. Constants for vtables/globals as `public const uint`.
- Test: `LowRangeVector.Replay("XXXXXXXX_family.json", count, m => { switch (m.Entry) { ... } })`; the vector is
  the INativeMemory; a test host derived from RecordingObjectHost logs each callee with
  `Machine.Call(0x...).Ecx(..).Arg(..).Data(..).Add()` in the generator's format and returns the vector's chosen
  value (pass it as an extra in the vector, e.g. `deferred=1`). Replay asserts calls and every region after.
- Return values: assert `m.Eax` only for functions that return something.

## Lessons
- Stub pages are 0x400 each (code, 16-entry return table at +0x380, counter at +0x3C0).
- 0x8F8490 (-0.01f) style rodata constants: read the real bytes into a region and use the bits as a C# constant.
- fld/fadd float sums: `(float)((double)a + b)` matched so far.

## Batch log
- L1 6294944: 0x401000..0x4015CC (15): ResetScales, f256_ad_pic_2 picture screen (vtable AF2028: dtor/delete, draw
  4010E4, curtain 40115C), f256_backtext screen (AF2060: dtor/delete, draw 40131C), texture list register/release
  (A3A6C0/C8 via 81A934/829DE0), controller AF20C0 (delete 401438, create 401504 singleton A3A6DC, step 4015CC via
  table 9A2D68). 46 vectors. Suite 5740, coverage 13.389%.
- L2 2259291: 0x406714..0x40743C (22): CharacterFigure (vtable AF2308, 0x194 bytes, slots A3ABD4), OnlineSceneGlobals.
  120 vectors. Place mode 5 only tested for variants 0-3 (original indexes a 4-entry stack table). Suite 5748, 13.639%.
- L3 6f27216: 0x40287C..0x403194 (21): MessageCaptions, ParkedTask, StartGameScreenNative, SystemSaveChecks. 71 vectors.
  Harness: Stub(relative=True) prints stack pointers as stack+N (LowRangeCall.StackAt). Suite 5749, 13.680%.
- L4 781b182: 0x4045DC..0x4066F0 (17): StartGameModeEntries, CharacterSelectRows, DeletingDestructors. 68 vectors.
  Harness: Stub(writes=[(arg, dword)]). 0x404040 is NOT a function (mid-instruction inside 0x403FB4, already ported as
  Mode18); left unported. CreateCaption(0x406374) throws for args other than 0/2 (original passes uninitialised stack).
  Suite 5751, 13.735%.
- L5 7924795: 0x4015F8..0x402824 (13): AdvertisementScreens steps, SlotWindows (0x401664 full), SaveProbeSteps,
  IdleStepTask. 76 vectors. Harness: log entries 0x400 (LOG_SHIFT 10, 0x100 entries), negative deref skip,
  Stub(fills=[(arg, bytes)]), scenario(patches=[(addr, code)]). Suite 5761, 14.061%.

## Parallel workflow (since L2)
- Helpers: Agent with isolation "worktree", prompt = "Read /mnt/project-files/psobb/HELPER-BRIEF.md ..." + range.
  Worktrees start on main: helpers `git reset --hard feature/csharp` first.
- .claude/ is in .git/info/exclude (otherwise ship_low's stash -u would sweep the live worktrees).
- Integrate: `git -C W diff src2/oracle/vectors_low.py > p; git apply -3 p` then resolve main()/Stub conflicts by
  hand (union the Stub kwargs, keep every generator), copy new files, regen vectors_low.py and confirm every earlier
  fixture is byte-identical (git status clean for Golden), then ship_low.sh. Ship takes ~45 s.
- Remove finished worktrees: `git worktree remove --force .claude/worktrees/agent-X && git branch -D worktree-agent-X`.
- L6 2e74220: 0x4074D4..0x407F3C (31): SaveDataCheckTask (AF23B0, A3ACF0, state table 9A2FA0), SaveCheckPrompt
  (AF2438, A3AD08). 199 vectors. Weakness: 0x61CDB0, 0x7083D4, 0x6C78A0, 0x6C3E24, 0x782F84, 0x415700/138,
  0x694C6C, 0x70873C logged with no args (some sites push nothing). Brief now requires logging pushed args.
  Suite 5762, 14.119%.
- L7 a783978: 0x40906C..0x409E88 (15): EndingCredits (AF25E8) and EndingFade (AF2620). 75 vectors. Harness:
  Stub(table=256 bytes) returns table[low byte of arg0] (ctype stubs), table at page+0x280 (body <= 0x280).
  Float vectors run with fpcw 0x027F. Suite 5763, 14.208%.
- L8 552fb07: 0x40A080..0x40AE0C (18): EndingFadeLevel, EndingCamera (AF2680), EndingStage (AF26F0), EndingEffectRing
  (AF2750), EndingSavePrompt (state table 9A3094). 81 vectors. Harness: Stub(st0=True) also flds the return value.
  Suite 5764, 14.284%.
- L9 2d72ddc: 0x4080AC..0x408F21 (29): SaveCheckPromptMessages, AdDrawLineTask (AF2540/AF2550), ModelPreviewTask.
  130 vectors. 0x82DC9C runs for real; port uses a private double SignedSquareRoot (FloatingPointMath.SquareRoot
  rounds to float, which differs under X87_DOUBLE). Suite 5765, 14.370%.
- L10 f3fcd8b: 0x40C03C..0x40CF30 (20): ScreenDecorations (DecorationOverlay AF2930, DecorationSet AF2998, FramePanels
  AF29F8, EffectGrid AF2A80). 104 vectors. 0x50A0EC (EffectSpawn, managed port) stubbed as host SpawnEffect with
  table= answers. Suite 5786, 14.944% (2607 functions; jump includes the other session's batches).
- L11 f319de3: 0x40AE34..0x40BF40 (24): EndingSaveMenu (40AE34 = state 0 of EndingSavePrompt's table 9A3090; could be
  folded into EndingSavePrompt later), SlotScreen, ScreenIconPanel AF27B0, ScreenCaptions AF2810, ScreenCursorEffects
  AF2870, ScreenBurstEffects AF28D0. 96 vectors. Suite 5787, 15.044%.
- L12 9a5e4b6: 0x40D234..0x40E004 (19): EffectSweep, FrameWindows (AF2AE0, A3AE0C/10), Scene2ChoiceScreen (AF2BA0),
  SlotList (AF2C38) + SlotListEntry (AF2C48). 111 vectors. L5's ISlotWindowHost.SetFrameRecord still models 0x40D3AC
  as a host call (now ported as FrameWindows.AddRecord). Suite 5788, 15.127%.

## PAUSED 2026-12-01 01:40Z (user out of usage)
- Last shipped: L12 9a5e4b6 (0x40D234..0x40E004). Nothing unpushed on feature/csharp.
- Helpers stopped mid-draft; their worktrees are kept under .claude/worktrees (uncommitted, unreviewed):
  agent-a990bebcdce6a4f05 = 0x40E148..0x40F360 (partial: generator + MenuInput/SaveDeviceMonitors/SlotListEntries/
  SummaryWindows + fixture), agent-a42f604d5a1d193e9 = 0x40F674..0x410588, agent-adfb5a1383421545d = 0x4106E4..0x410DD8,
  agent-a82434e1462dff88b = 0x411050..0x411B7C. Container restarts wipe agent state; treat these as drafts to redo
  or resume (SendMessage to the agent id resumes it from its transcript if it still exists).
- Resume: next ranges start at 0x40E148; missing.py 0x40E148 0x412800 lists them.
