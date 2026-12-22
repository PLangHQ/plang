#!/bin/bash
# Measures the builder's writer on four goals, N builds each, cache off, and prints one line per build.
#   Tools/Build/measure.sh <m2|m4|m10|weekly|all> [runs=5]
# The goals are written into a temp folder when this runs (never into the repo, so `plang build` of the
# repo never picks them up). The decider/OpenAI key comes from the vault, never echoed:
#   getsecret typesafe_api_key | plang build …
# Per build: Signature of each read step (`{"nonce":"ignore"}` or null), the steps whose shape is not
# read+set (m4/m10), StepBroken count, the writer's time (ms) from the debug trace, and the debug `usage`
# line (an estimate: it does not move with the model). Add the rows to record.md by hand after judging
# the .pr against the goal (never a guess: `?` with a word on why).
set -u
export PATH=$HOME/.claude/keys/getsecret/bin:$PATH
PLANG="$(cd "$(dirname "$0")/../.." && pwd)/PlangConsole/bin/Debug/net10.0/plang"
WHAT=${1:-all}; RUNS=${2:-5}
TMP=$(mktemp -d); trap 'rm -rf "$TMP"' EXIT

goal() { # <name> -> writes $TMP/<name>/Start.goal (or WeeklyReport.goal) from stdin
  mkdir -p "$TMP/$1"; cat > "$TMP/$1/${2:-Start}.goal"; }

goal m2 <<'EOF'
Start
- read file 'config.plang', ignore nonce, write to %first%
- read file 'config.plang', write to %plain%
EOF

goal m4 <<'EOF'
Start
- write "x" to 'config.plang'
- read file 'config.plang', ignore nonce, write to %first%
- read file 'config.plang', ignore nonce, write to %again%
- read file 'config.plang', write to %plain%
EOF

goal m10 <<'EOF'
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

goal weekly WeeklyReport <<'EOF'
WeeklyReport
- list files in '/logs', pattern "*.log", write to %files%
- set %errors% = []
- foreach %files%, call ScanFile file=%item%
- if %errors% is empty
    - write out "No errors this week"
    - return
- if %files% is a list
    - write out "Scanned %files.count% logs"
- render template "report.html", errors=%errors%, write to %html%
- save %html% to file '/reports/week.html'
- call SendReport to="ops@example.com", subject="Weekly report", on error call LogError
- write out "Report sent" to "log" channel
EOF

one() { # <name> <pr file> <run>
  local d="$TMP/$1" pr="$2" i="$3" f=Start
  [ "$1" = weekly ] && f=WeeklyReport
  cd "$d" && rm -rf .build
  getsecret typesafe_api_key | "$PLANG" build --app.setting.create=true --build.setting='{"cache":"skip"}' \
    --debug.setting='{"goal":"/system/builder/BuildGoal/Properties","llm":{"response":true},"length":{"max":400000}}' \
    2>"$d/err$i.txt" >"$d/out$i.txt"
  local p=".build/$(echo $f | tr A-Z a-z).pr"
  local u t
  u=$(grep -m1 'usage = ' "$d/err$i.txt" | grep -o '"input_tokens":[0-9]*,"output_tokens":[0-9]*')
  t=$(grep -m1 'AFTER\]: Step \[3\] of Properties' "$d/err$i.txt" | grep -o '([0-9.]* ms)')
  echo "$1 run $i: sig=$(jq -c '[.step[]|select(.text|test("^read"))|[.code[]|select(.module=="file" and .name=="read")|[.property[]?|select(.name=="Signature")|.value][0]]|.[0]]' $p 2>&1 | head -c 200)" \
       "steps=$(jq -c '[.step[]|[.code[]|.module+"."+.name]|join("+")]' $p 2>&1 | head -c 400)" \
       "ifs=$(jq -c '[.step[]|.code[]|select(.module=="condition")|[.name,([.property[]?|.name+"="+(.value|tostring)]|join(","))]]' $p 2>&1 | head -c 400)" \
       "broken=$(jq '[..|objects|select(.key?=="StepBroken")]|length' $p 2>&1 | head -c 10)" \
       "writer=$t usage={$u}"
}

for g in m2 m4 m10 weekly; do
  [ "$WHAT" = all ] || [ "$WHAT" = "$g" ] || continue
  for i in $(seq 1 "$RUNS"); do one "$g" x "$i"; done
done
