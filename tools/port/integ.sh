#!/bin/bash
# integ.sh agentid name1 name2 ... : copy untracked files from worktree into main, after word-level clash check of names
cd /home/user/moreno.psobb
id=$1; shift
for n in "$@"; do grep -rlw "$n" src2 --include=*.cs | head -2 | sed "s/^/NAMECLASH $n: /"; done
W=.claude/worktrees/agent-$id
FILES=$(cd $W && git status --porcelain --untracked-files=all | awk '$1=="??"{print $2}')
(cd $W && git status --porcelain | grep -v '^??')
for f in $FILES; do if [ -e "$f" ]; then echo "CLASH $f"; else mkdir -p "$(dirname $f)"; cp "$W/$f" "$f"; fi; done
git worktree remove --force $W && git branch -D -q worktree-agent-$id
echo "integrated $(echo $FILES | wc -w) files"
