#!/usr/bin/env bash
# Gate and ship one batch: build/ship.sh "Batch N: ..."   (all working-tree changes under src2/ are the batch)
# merge origin (no rebase), full regen (earlier fixtures must stay byte-identical), build 0/0, full suite,
# coverage (no duplicates), PROGRESS.md, commit as the user's identity, push to feature/csharp.
set -euo pipefail
cd /home/user/moreno.psobb
export PATH=/root/.dotnet:$PATH DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1 UC_IGNORE_REG_BREAK=1
MSG="$1"
PY=build/venv313/bin/python
GIT="git -c user.name=Denveous -c user.email=tward1189@proton.me -c commit.gpgsign=false"
[ "$(git rev-parse --abbrev-ref HEAD)" = feature/csharp ] || { echo "not on feature/csharp"; exit 1; }

echo "== merge origin"
git fetch -q origin feature/csharp
if ! git merge-base --is-ancestor FETCH_HEAD HEAD; then
  git stash push -u -q -m ship
  $GIT merge --no-edit FETCH_HEAD
  git stash pop -q
fi

echo "== regen"
NEWFIX=$(git status --porcelain --untracked-files=all src2/PsoBB.Tests/Golden | awk '$1=="??"{print $2}' | sort)
$PY -B src2/oracle/vectors.py > build/ship_regen.log 2>&1 || { tail -20 build/ship_regen.log; exit 1; }
CHANGED=$(git status --porcelain src2/PsoBB.Tests/Golden | awk '$1!="??"{print $2}')
if [ -n "$CHANGED" ]; then echo "earlier fixtures changed:"; echo "$CHANGED"; exit 1; fi
NEWFIX2=$(git status --porcelain --untracked-files=all src2/PsoBB.Tests/Golden | awk '$1=="??"{print $2}' | sort)
[ "$NEWFIX" = "$NEWFIX2" ] || { echo "regen produced a different fixture set"; diff <(echo "$NEWFIX") <(echo "$NEWFIX2"); exit 1; }

echo "== build"
dotnet build src2/PsoBB.slnx -c Release > build/ship_build.log 2>&1 || { grep -E "error|warning" build/ship_build.log | sort -u | head -30; exit 1; }
grep -q " 0 Warning(s)" build/ship_build.log && grep -q " 0 Error(s)" build/ship_build.log || { grep -E "warning|error" build/ship_build.log | sort -u | head -30; exit 1; }

echo "== suite"
dotnet test src2/PsoBB.Tests/PsoBB.Tests.csproj -c Release --no-build > build/ship_test.log 2>&1 || { grep -E "Failed|Error Message" -A3 build/ship_test.log | head -60; exit 1; }
LINE=$(grep -E "^(Passed|Failed)!" build/ship_test.log | tail -1)
PASSED=$(echo "$LINE" | sed -E 's/.*Passed: *([0-9]+).*/\1/')
TOTAL=$(echo "$LINE" | sed -E 's/.*Total: *([0-9]+).*/\1/')
[ "$PASSED" = "$TOTAL" ] || { echo "$LINE"; exit 1; }
echo "$LINE"

echo "== coverage"
python3 src2/tools/coverage.py > build/ship_cov.log 2>&1 || { grep duplicate build/ship_cov.log; exit 1; }
head -4 build/ship_cov.log

echo "== progress"
python3 src2/tools/progress_site.py --md PROGRESS.md --suite "$PASSED/$TOTAL" --pending "$MSG" > /dev/null

echo "== commit"
git add -A src2 PROGRESS.md HANDOFF.md tools/port
$GIT commit -q -m "$MSG"
git log --oneline -1

echo "== push"
for i in 1 2 3 4; do
  if git push -q origin HEAD:feature/csharp; then echo pushed; exit 0; fi
  git fetch -q origin feature/csharp
  $GIT merge --no-edit FETCH_HEAD || exit 1
  sleep $((i * 4))
done
echo "push failed"; exit 1
