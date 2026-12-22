#!/bin/bash
# Measures the builder's writer, cache off, one line per build.
#   Tools/Build/measure.sh <m2|m4|m10|weekly|reg|all> [runs=5]
#   m2, m4, m10   the 2-, 4- and 10-step `ignore nonce` goals (written below), N builds each
#   weekly        WeeklyReport, from the decider fixture, N builds each (prints the `if` steps)
#   reg           the regression set, built once each, every step printed with its actions to be judged:
#                 Checkout, WeeklyReport, Show, Guard, Compare, Page (steps from the decider fixture
#                 PLang.Tests/Wire/App/Decider/pick_golden.json) and Decide, EmitBuildEvent, BuilderChannel,
#                 HandlePermissionDenied (copied from their own files under os/system/): no second copy.
# The goals are written into a temp folder when this runs (never into the repo, so `plang build` of the
# repo never picks them up). The key comes from the vault, never echoed: getsecret typesafe_api_key | plang build …
# Per build (m2/m4/m10/weekly): Signature of each read step, the steps' shape, StepBroken count, the writer's
# time (ms) from the debug trace, and the writer's PromptTokens, CompletionTokens and CachedTokens.
# Add the rows to record.md by hand after judging the .pr against the goal (`?` with a word on why, never a guess).
set -u
export PATH=$HOME/.claude/keys/getsecret/bin:$PATH
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PLANG="$ROOT/PlangConsole/bin/Debug/net10.0/plang"
FIXTURE="$ROOT/PLang.Tests/Wire/App/Decider/pick_golden.json"
WHAT=${1:-all}; RUNS=${2:-5}
TMP=$(mktemp -d); [ -n "${KEEP:-}" ] && echo "kept: $TMP" || trap 'rm -rf "$TMP"' EXIT   # KEEP=1 keeps the temp folder to read

goal() { # <dir> <file> -> writes $TMP/<dir>/<file>.goal from stdin
  mkdir -p "$TMP/$1"; cat > "$TMP/$1/$2.goal"; }

fixture() { # <name> -> the goal of that fixture, rebuilt from its steps (indent, comments) and its header
  mkdir -p "$TMP/$1"
  jq -r --arg n "$1" '.[]|select(.name==$n)|
    ((.user|split("\n")|.[(index("Goal, as written:")+2):]|map(select(test("^\\s+/ ")))|map(sub("^\\s+";""))|.[]),
     $n,
     (.step[]|"    "*.indent+"- "+.text))' "$FIXTURE" > "$TMP/$1/$1.goal"  # a fixture's step 0 carries the goal's own comment again: header only
}

osgoal() { mkdir -p "$TMP/$1"; cp "$ROOT/os/$2" "$TMP/$1/$1.goal"; }

goal m2 Start <<'EOF'
Start
- read file 'config.plang', ignore nonce, write to %first%
- read file 'config.plang', write to %plain%
EOF

goal m4 Start <<'EOF'
Start
- write "x" to 'config.plang'
- read file 'config.plang', ignore nonce, write to %first%
- read file 'config.plang', ignore nonce, write to %again%
- read file 'config.plang', write to %plain%
EOF

goal m10 Start <<'EOF'
Start
- set %config% = {"mode": "fast"}
- write %config% to 'workspace/config.plang'
- read file 'workspace/config.plang', ignore nonce, write to %first%
- assert %first.mode% equals "fast"
- read file 'workspace/config.plang', ignore nonce, write to %again%
- assert %again.mode% equals "fast"
- read file 'workspace/config.plang', write to %plain%
- read file 'workspace/config.plang', write to %replayed%, on error write to %error%
- assert %error.key% equals "NonceReplay"
- delete file 'workspace/config.plang'
EOF

for n in Checkout WeeklyReport Show Guard Compare Page; do fixture "$n"; done
osgoal Decide system/builder/BuildGoal/Decide.goal
osgoal EmitBuildEvent system/builder/EmitBuildEvent.goal
osgoal BuilderChannel system/builder/BuilderChannel.goal
osgoal HandlePermissionDenied system/permission/HandlePermissionDenied.goal

build() { # <dir> <run> -> builds $TMP/<dir>, leaves the trace in err<run>.txt; the vault sometimes doesn't answer under load: up to 4 tries
  cd "$TMP/$1"
  for try in 1 2 3 4; do
    rm -rf .build
    getsecret typesafe_api_key | "$PLANG" build --app.setting.create=true --build.setting='{"cache":"skip"}' \
      --debug.setting='{"goal":"/system/builder/BuildGoal/Properties","step":3,"length":{"max":2000000}}' \
      2>"$TMP/$1/err$2.txt" >"$TMP/$1/out$2.txt"
    grep -q 'no one gave one' "$TMP/$1/out$2.txt" || break
    sleep 10
  done
}

# every step with its actions, the bodies of a condition nested in { }
STEPS='def act: .module+"."+.name+"("+([.property[]?|.name+"="+(.value|tostring|.[0:60])]|join(", "))+")"
  +(if (.child // [])|length>0 then " { "+([.child[]|[.code[]|act]|join("; ")]|join(" | "))+" }" else "" end);
  .step[]|"["+(.index|tostring)+"] "+(.text|.[0:70])+"\n      => "+([.code[]|act]|join("; "))'

prof() { # the goal's own .pr: Start's for m2/m4/m10, else the dir's name lowercased
  case "$1" in m[0-9]*) echo "$TMP/$1/.build/start.pr";; *) echo "$TMP/$1/.build/$(echo "$1" | tr A-Z a-z).pr";; esac; }

one() { # <dir> <run>
  local d="$1" i="$2" p u t
  build "$d" "$i"
  p=$(prof "$d")
  # the writer's own numbers are on its result (%answer%): PromptTokens, CompletionTokens (Luna's thinking is billed
  # as output, so this is the real cost), CachedTokens. The `usage = {input_tokens…}` line is the DECIDER's, not the writer's.
  u=$(grep -m3 -E '^\s+(PromptTokens|CompletionTokens|CachedTokens) = ' "$TMP/$d/err$i.txt" | tr -d ' ' | tr '\n' ' ')
  t=$(grep -m1 'AFTER\]: Step \[3\] of Properties' "$TMP/$d/err$i.txt" | grep -o '([0-9.]* ms)')
  echo "$d run $i: sig=$(jq -c '[.step[]|select(.text|test("^read"))|[.code[]|select(.module=="file" and .name=="read")|[.property[]?|select(.name=="Signature")|.value][0]]|.[0]]' "$p" 2>&1 | head -c 200)" \
       "steps=$(jq -c '[.step[]|[.code[]|.module+"."+.name]|join("+")]' "$p" 2>&1 | head -c 400)" \
       "ifs=$(jq -c '[.step[]|.code[]|select(.module=="condition")|[.name,([.property[]?|.name+"="+(.value|tostring)]|join(","))]]' "$p" 2>&1 | head -c 400)" \
       "broken=$(jq '[..|objects|select(.key?=="StepBroken")]|length' "$p" 2>&1 | head -c 10)" \
       "writer=$t tokens: $u"
}

reg() { # <dir> -> builds once, prints the goal's steps as built
  build "$1" 1
  local p; p=$(prof "$1")
  [ -f "$p" ] || { echo "### $1 NOT BUILT"; grep -v '^\s*at \|unreached' "$TMP/$1/out1.txt" | tail -6 | cut -c1-250; return; }
  echo "### $1 broken=$(jq '[..|objects|select(.key?=="StepBroken")]|length' "$p" 2>&1 | head -c 10)"
  jq -r "$STEPS" "$p" 2>&1 | cut -c1-400
}

for g in m2 m4 m10; do
  [ "$WHAT" = all ] || [ "$WHAT" = "$g" ] || continue
  for i in $(seq 1 "$RUNS"); do one "$g" "$i"; done
done
if [ "$WHAT" = all ] || [ "$WHAT" = weekly ]; then
  for i in $(seq 1 "$RUNS"); do one WeeklyReport "$i"; done
fi
if [ "$WHAT" = all ] || [ "$WHAT" = reg ]; then
  for g in Checkout WeeklyReport Show Guard Compare Page Decide EmitBuildEvent BuilderChannel HandlePermissionDenied; do reg "$g"; done
fi
