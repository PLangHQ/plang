#!/bin/bash
# Measures how the builder builds the `before/after action …` steps (the action-event-path question), cache off.
#   Tools/Build/measure-event.sh [runs=3] [markruns=5] [jobs=4]
# Wordings A-L (one goal each, built RUNS times) and Mark (doc/events.md's example, MARKRUNS times), in a temp folder
# (never in the repo). Every build is a fresh app (the builder reuses prior steps by position otherwise). Per build one
# line: the bind step as built (Event, When, the actions it holds), RIGHT/MISS against what the words say, the
# writer's time and tokens. The key comes from the vault, never echoed: getsecret typesafe_api_key | plang build …
# Right = the step is ONE on.event whose Event, When and called goal are what the wording says, no action extra.
set -u
export PATH=$HOME/.claude/keys/getsecret/bin:$PATH
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PLANG="$ROOT/PlangConsole/bin/Debug/net10.0/plang"
RUNS=${1:-3}; MARKRUNS=${2:-5}; JOBS=${3:-4}
TMP=$(mktemp -d); [ -n "${KEEP:-}" ] && echo "kept: $TMP" || trap 'rm -rf "$TMP"' EXIT
export TMP PLANG

# id | the bind step | expected Event | When | called goal | callee goal body | extra steps after the bind
cases() { cat <<'EOF'
A|before action output.write call Mark|%!app.module.output.write.on.start%|before|Mark|
B|before action output.write call Mark|%!app.module.output.write.on.start%|before|Mark|write out "one"
C|before action output.write call Count|%!app.module.output.write.on.start%|before|Count|write out "one"
D|after action output.write call CaptureWrite|%!app.module.output.write.on.start%|after|CaptureWrite|
E|before action file.read call Count|%!app.module.file.read.on.start%|before|Count|
F|before action http.get call Count|%!app.module.http.get.on.start%|before|Count|
G|after action output.write call Count|%!app.module.output.write.on.start%|after|Count|
H|before action file.read call OverrideFileRead|%!app.module.file.read.on.start%|before|OverrideFileRead|
I|before action output.write, call Mark|%!app.module.output.write.on.start%|before|Mark|
J|after step call Count|%!app.type.step.on.start%|after|Count|
K|before each goal call Count|%!app.type.goal.on.start%|before|Count|
L|before the app starts, call Say|%!app.on.start%|before|Say|
EOF
}

# the whole step built: the actions it holds, and whether it is the one on.event the words say
check() { # <pr> <expected Event> <When> <callee>
  jq -r --arg ev "$2" --arg wh "$3" --arg cl "$4" '
    def val: (.value|if type=="string" then . else tojson end);
    ([.step[]|select(.code[0].module=="on" and .code[0].name=="event")]) as $b
    | if ($b|length)!=1 then "NO-BIND(\($b|length) on.event steps)"
      else $b[0] as $s | ($s.code|length) as $n | $s.code[0] as $a
        | ([$a.property[]?|select(.name=="Event")|val][0]) as $e
        | ([$a.property[]?|select(.name=="When")|val][0]) as $w
        | ([$a.property[]?|select(.name=="Action")|tojson][0] // "") as $act
        | "event=\($e) when=\($w) call=\(if ($act|contains("\"\($cl)\"")) then $cl else $act[0:80] end) actions=\($n)"
          + (if $e==$ev and $w==$wh and ($act|contains("\"\($cl)\"")) and $n==1 then " RIGHT" else " MISS" end)
      end' "$1" 2>&1 | head -c 400
}
export -f check

run() { # <id> <run> <step> <Event> <When> <callee> <extra>
  local id=$1 i=$2 d="$TMP/$1_$2"
  mkdir -p "$d"; cd "$d" || return
  {
    if [ "$id" = Mark ]; then
      printf 'Start\n- set %%marks%% = 0\n- before action output.write call Mark\n- write out "one"\n- write out "two"\n- write out "marks: %%marks%%"\n\nMark\n- set %%marks%% = %%marks%% + 1\n'
    else
      printf 'Start\n- %s\n' "$3"
      [ -n "$7" ] && printf -- '- %s\n' "$7"
      printf '\n%s\n- set %%n%% = 1\n' "$6"
    fi
  } > Start.goal
  for try in 1 2 3 4 5 6 7 8; do
    rm -rf .build
    getsecret typesafe_api_key | "$PLANG" build --app.setting.create=true --build.setting='{"cache":"skip"}' \
      --debug.setting='{"goal":"/system/builder/BuildGoal/Properties","step":3,"length":{"max":2000000}}' \
      2>err.txt >out.txt
    grep -q 'no one gave one' out.txt || break
    sleep $((5 + RANDOM % 15))
  done
  local u t r
  u=$(grep -m3 -E '^\s+(PromptTokens|CompletionTokens|CachedTokens) = ' err.txt | tr -d ' ' | tr '\n' ' ')
  t=$(grep -m1 'AFTER\]: Step \[3\] of Properties' err.txt | grep -o '([0-9.]* ms)')
  if [ -f .build/start.pr ]; then
    r="$(check .build/start.pr "$4" "$5" "$6") broken=$(jq '[..|objects|select(.key?=="StepBroken")]|length' .build/start.pr) steps=$(jq -c '[.step[]|[.code[]|.module+"."+.name]|join("+")]' .build/start.pr)"
  else r="NOT-BUILT $(grep -v '^\s*at ' out.txt | tail -2 | tr '\n' ' ' | cut -c1-200)"; fi
  echo "$id run $i: $r writer=$t tokens: $u" > "$TMP/res_${id}_$i.txt"
}
export -f run

jobs_list="$TMP/jobs.txt"; : > "$jobs_list"
only() { [ -z "${ONLY:-}" ] || [[ " $ONLY " == *" $1 "* ]]; }   # ONLY="A Mark" measures just those
while IFS='|' read -r id step ev wh cl extra; do
  only "$id" || continue
  for i in $(seq 1 "$RUNS"); do printf '%s\t%s\t%s\t%s\t%s\t%s\t%s\n' "$id" "$i" "$step" "$ev" "$wh" "$cl" "$extra" >> "$jobs_list"; done
done < <(cases)
only Mark && for i in $(seq 1 "$MARKRUNS"); do printf 'Mark\t%s\tbefore action output.write call Mark\t%%!app.module.output.write.on.start%%\tbefore\tMark\t\n' "$i" >> "$jobs_list"; done

xargs -a "$jobs_list" -d '\n' -P "$JOBS" -I{} bash -c 'IFS=$'"'"'\t'"'"' read -r id i step ev wh cl extra <<< "$1"; run "$id" "$i" "$step" "$ev" "$wh" "$cl" "$extra"' _ {}

for f in $(ls "$TMP"/res_*.txt | sort -V); do cat "$f"; done
echo
for id in A B C D E F G H I J K L Mark; do
  n=$(cat "$TMP"/res_${id}_*.txt 2>/dev/null | grep -c ' RIGHT'); t=$(ls "$TMP"/res_${id}_*.txt 2>/dev/null | wc -l)
  echo "$id: $n/$t right"
done
