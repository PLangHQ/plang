#!/bin/bash
# Measures the builder's known misbuilds (the backlog's "The builder" and "The builder bot's" lists), cache off.
#   Tools/Build/measure-misbuilds.sh [ids...]        every case, or just the ids given
#   RUNS=3 JOBS=2 KEEP=1 Tools/Build/measure-misbuilds.sh remove clear
# Each case is a small goal written into a temp folder (never the repo), built RUNS times in a lasting app cleared of
# the run before (app.sh; the builder reuses prior steps by position otherwise). Per build one line: RIGHT/MISS against the case's words, the writer's
# tokens, Cost and time. A MISS keeps its files: the formal built (`formal.txt`), the writer's raw answer
# (`answer.txt`, from `--debug llm.response`) and the decider's scores per step (`decider.txt`, the `=> decider:` part of
# the writer's user message). With KEEP=1 the whole temp folder stays. The key comes from the vault, never echoed.
# Right = every EXPECT regex matches the built goal's formal (one line per step with its actions) and no FORBID does;
# a case with SAME is right when the formal equals that of a committed, known-right .pr.
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
. "$ROOT/Tools/Build/app.sh"
PLANG="$ROOT/PlangConsole/bin/Debug/net10.0/plang"
RUNS=${RUNS:-3}; JOBS=${JOBS:-2}
TMP=${OUT:-$(mktemp -d)}; mkdir -p "$TMP"
[ -n "${KEEP:-}" ] || [ -n "${OUT:-}" ] && echo "kept: $TMP" || trap 'rm -rf "$TMP"' EXIT
export TMP PLANG ROOT RUNS

# one line per step: [i] text => module.action(Name=value, …) { children }
FORMAL='def act: .module+"."+.name+"("+([.property[]?|.name+"="+(.value|tostring|.[0:4000])]|join(", "))+")"
  +(if (.child // [])|length>0 then " { "+([.child[]|[.code[]|act]|join("; ")]|join(" | "))+" }" else "" end);
  recurse(.child[]?)|.step[]|"["+(.index|tostring)+"] "+([.code[]|act]|join("; "))'
export FORMAL

# cases: id | goal files (path<TAB>text, in the case dir) | EXPECT (; separated regexes) | FORBID (; separated) | SAME (a .pr)
caseof() {
  case "$1" in
  remove)  FILES="Start.goal"; G_Start='Start
- remove %x%'; EXPECT='variable\.remove'; FORBID='file\.delete';;
  clear)   FILES="Start.goal"; G_Start='Start
- set %x% = [1, 2, 3]
- clear %x%, write to %y%'; EXPECT='variable\.set\(Name=%x%, Value=null;variable\.set\(Name=%y%'; FORBID='output\.write;variable\.clear;list\.remove;list\.query';;
  returnit) FILES="Start.goal"; G_Start='Start
- ask user "Allow it? y or n", write to %answer%
- if %answer% is '"'y'"', give %identity% permission to %verb% %path% for this run only, return it
- if %answer% is '"'a'"', give %identity% permission to %verb% %path%, return it'; EXPECT='Right=y\).*goal\.return\(Data=%!data%\);Right=a\).*goal\.return\(Data=%!data%\)'; FORBID='';;
  clearscalar) FILES="Start.goal"; G_Start='Start
- set %x% = "hello"
- clear %x%, write to %y%'; EXPECT='variable\.set\(Name=%x%, Value=null;variable\.set\(Name=%y%'; FORBID='output\.write;variable\.clear;list\.remove;list\.query';;
  clearlist|cleardict|clearparam|emptylist|emptydict|emptyparam|temalist)
    local word=clear; case "$1" in empty*) word=empty;; tema*) word='tæma';; esac
    local cart='["apple", "pear"]'; case "$1" in *dict) cart='{"apple": 2, "pear": 1}';; esac
    FILES="Start.goal"
    case "$1" in
      *param) G_Start="Start
- call Reset cart=%items%

Reset
- $word %cart%";;
      temalist) G_Start="Start
- set %karfa% = $cart
- $word %karfa%";;
      *) G_Start="Start
- set %cart% = $cart
- $word %cart%";;
    esac
    local v=cart; [ "$1" = temalist ] && v=karfa
    EXPECT="variable\.set\(Name=%$v%, Value=null"; FORBID='variable\.clear;list\.query;list\.remove;variable\.remove';;
  removecart) FILES="Start.goal"; G_Start='Start
- set %cart% = ["apple", "pear"]
- remove %cart%'; EXPECT='variable\.remove\(Name=%cart%'; FORBID='variable\.clear;list\.remove;Value=null';;
  sortlit) FILES="Start.goal"; G_Start='Start
- sort [3, 1, 2] by size
- write out %!data%'; EXPECT='list\.query;output\.write\(Data=%!data%'; FORBID='variable\.set';;
  sortwrite) FILES="Start.goal"; G_Start='Start
- sort [3, 1, 2] by size and write it out'; EXPECT='list\.query\(.*output\.write\(Data=%!data%'; FORBID='variable\.set';;
  sortback) FILES="Start.goal"; G_Start='Start
- set %people% = [{"age": 9}, {"age": 2}]
- sort %people% by age'; EXPECT='list\.query\(List=%people%;variable\.set\(Name=%people%'; FORBID='';;
  sortif) FILES="Start.goal"; G_Start='Start
- set %people% = [{"age": 9}, {"age": 2}]
- set %x% = true
- if %x%, sort %people% by age, write to %sorted%'; EXPECT='condition\.if\(.*\{ .*list\.query\(List=%people%.*variable\.set\(Name=%sorted%.*\}'; FORBID='';;
  removeunset) FILES="Start.goal"; G_Start='Start
- remove %cart%'; EXPECT='variable\.remove\(Name=%cart%'; FORBID='list\.remove;Value=null';;
  clearall) FILES="Start.goal"; G_Start='Start
- set %a% = 1
- set %b% = 2
- clear all variables'; EXPECT='variable\.clear'; FORBID='variable\.remove;list\.remove;Value=null';;
  additem) FILES="Start.goal"; G_Start='Start
- set %cart% = ["pear"]
- add "apple" to %cart%'; EXPECT='list\.add'; FORBID='variable\.set\(Name=%cart%, Value=(?!\[).*list\.add';;
  removeitem) FILES="Start.goal"; G_Start='Start
- set %cart% = ["apple", "pear"]
- remove "apple" from %cart%'; EXPECT='list\.remove'; FORBID='';;
  sortpeople) FILES="Start.goal"; G_Start='Start
- set %people% = [{"name": "b"}, {"name": "a"}]
- sort %people% by name'; EXPECT='list\.(sort|query)'; FORBID='';;
  # never-set: is a variable there (variable.exists), against what it holds (isempty / null)
  nsexists|nsset|nsnotset|nsdefined|nsnobody|nsis)
    local w; case "$1" in
      nsexists) w='if variable %x% exists';; nsset) w='if %x% is set';; nsnotset) w='if %x% is not set';;
      nsdefined) w='if %x% is defined';; nsnobody) w='if nobody gave a %x%';; nsis) w='ef %x% er ekki skilgreint';;
    esac
    FILES="Start.goal"; G_Start="Start
- $w, write out \"x\""
    EXPECT='variable\.exists\(Name=%x%\);.*condition\.if\(Left=%!data%'; FORBID='file\.exists;condition\.compare'
    case "$1" in nsnotset|nsnobody|nsis) EXPECT="$EXPECT"';Right=false';; esac;;
  nscheck) FILES="Start.goal"; G_Start='Start
- check if %x% exists, write to %y%'; EXPECT='variable\.exists\(Name=%x%\); variable\.set'; FORBID='file\.exists;condition';;
  nsdoor) FILES="Start.goal"; G_Start='Start
- check if variable %!app.system% exists, write to %twice%'; EXPECT='variable\.exists\(Name=%!app\.system%\); variable\.set'; FORBID='condition';;
  nsfile|nspath)
    local w="if 'a.txt' exists"; local pre=""
    [ "$1" = nspath ] && w='if %path% exists' && pre="- set %path% = 'a.txt'
"
    FILES="Start.goal"; G_Start="Start
$pre- $w, write out \"x\""
    EXPECT='file\.exists.*condition\.if\(Left=%!data%'; FORBID='variable\.exists';;
  nsempty|nsblank|nsfilled|nsis2)
    local w; case "$1" in
      nsempty) w='if %x% is empty';; nsblank) w='if %x% is blank';; nsfilled) w='if %x% has not been filled in';; nsis2) w='ef %x% er tómt';;
    esac
    FILES="Start.goal"; G_Start="Start
- $w, write out \"x\""
    EXPECT='condition\.if\(.*isempty'; FORBID='variable\.exists';;
  nsnophone) FILES="Start.goal"; G_Start='Start
- set %user% = {"name": "a"}
- if there'"'"'s no phone on %user%, write out "x"'; EXPECT='condition\.if\(.*isempty'; FORBID='variable\.exists';;
  nsnophone2) FILES="Start.goal"; G_Start='Start
- if there'"'"'s no phone, write out "x"'; EXPECT='condition\.if\(.*isempty'; FORBID='';;
  nsdefault) FILES="Start.goal"; G_Start='Start
- set default %cc% to empty'; EXPECT='variable\.set\(.*Value=null;Default=true'; FORBID='';;
  nstoempty|nstonothing)
    local w='set %x% to empty'; [ "$1" = nstonothing ] && w='stilltu %x% á ekkert'
    FILES="Start.goal"; G_Start="Start
- $w"
    EXPECT='variable\.set\(.*Value=null'; FORBID='variable\.clear';;
  nscall) FILES="Start.goal"; G_Start='Start
- call Save phone=empty

Save
- write out %phone%'; EXPECT='goal\.call\(.*"phone".*"value":null'; FORBID='';;
  nsgone) FILES="Start.goal"; G_Start='Start
- assert %x% does not exist'; EXPECT='variable\.exists\(Name=%x%\); assert\.isFalse'; FORBID='assert\.isNull';;
  nswords) FILES="Start.test.goal"; G_Start_test="$(cat "$ROOT/test/plan/never-set/module/variable/exists/AsksFromTheWords.test.goal")"; EXPECT='\[0\] variable\.exists;\[1\] variable\.exists;\[2\] variable\.exists'; FORBID='';;
  nsindex) FILES="Start.goal"; G_Start="$(cat "$ROOT/test/plan/never-set/start.goal")"; EXPECT='goal\.call'; FORBID='assert\.|output\.|variable\.';;
  nspathcall) FILES="Start.goal"; G_Start='Start
- call /a/condition/if/Stops
- call /a/assert/isNull/Stops
- call /a/output/write/Prints'; EXPECT='goal\.call'; FORBID='assert\.|output\.|condition\.';;
  # never-set: a condition about another variable makes no default
  nsnotsetset) FILES="Start.goal"; G_Start='Start
- if %x% is not set, set %y% = true'; EXPECT='variable\.exists\(Name=%x%\);.*Right=false\).*variable\.set\(.*%y%'; FORBID='Default=true';;
  # never-set: what a loop's item and key are
  fetext) FILES="Start.goal"; G_Start='Start
- set %words% = ["abc", "de"]
- foreach %words%, call CountWord item=%word%

CountWord
- write out %item%'; EXPECT='loop\.foreach\(Collection=%words%, Item=%word%\); goal\.call\(.*"item"'; FORBID='Key=';;
  fedict) FILES="Start.goal"; G_Start='Start
- set %dict% = {"a": 1}
- foreach %dict%, call Entry item=%entry%, key=%key%

Entry
- write out %entry%'; EXPECT='loop\.foreach\(Collection=%dict%, Item=%entry%, Key=%key%\).*"item".*"key"'; FORBID='';;
  feseen) FILES="Start.goal"; G_Start='Start
- set %x% = [1, 2]
- foreach %x%, set %seen% = %item%'; EXPECT='loop\.foreach\(Collection=%x%\); variable\.set\(Name=%seen%'; FORBID='Item=;Key=';;
  feitem) FILES="Start.goal"; G_Start='Start
- set %x% = [1, 2]
- foreach %x%, call X item=%item%

X
- write out %item%'; EXPECT='loop\.foreach\(Collection=%x%(, Item=%item%)?\); goal\.call\(.*"item"'; FORBID='Key=';;
  fesku) FILES="Start.goal"; G_Start='Start
- set %x% = {"a": 1}
- foreach %x% with key %sku%, call X code=%sku%

X
- write out %code%'; EXPECT='loop\.foreach\(Collection=%x%, Key=%sku%\); goal\.call\(.*"code"'; FORBID='Item=';;
  fecustomer) FILES="Start.goal"; G_Start='Start
- set %x% = [1, 2]
- set %customer% = "Ann"
- foreach %x%, call X customer=%customer%

X
- write out %customer%'; EXPECT='loop\.foreach\(Collection=%x%\); goal\.call\(.*"customer"'; FORBID='Item=;Key=';;
  feorder) FILES="Start.goal"; G_Start='Start
- set %orders% = [1, 2]
- foreach %orders%, call Ship order=%order%

Ship
- write out %order%'; EXPECT='loop\.foreach'; FORBID='';;
  permevent) FILES="PermissionDenied.goal"; G_PermissionDenied="$(cat "$ROOT/os/system/event/PermissionDenied.goal")"; SAME_PR="$ROOT/os/system/event/.build/permissiondenied.pr"; EXPECT=''; FORBID='';;
  actor)   FILES="Start.test.goal"; G_Start_test="$(cat "$ROOT/test/app/event/OtherActorDoesntSee/OtherActorDoesntSee.test.goal")"; SAME_PR="$ROOT/test/app/event/OtherActorDoesntSee/.build/otheractordoesntsee.test.pr"; EXPECT=''; FORBID='';;
  llmquery) FILES="Start.test.goal"; G_Start_test="$(cat "$ROOT/test/app/event/AfterEachLlmQuery/AfterEachLlmQuery.test.goal")"; SAME_PR="$ROOT/test/app/event/AfterEachLlmQuery/.build/aftereachllmquery.test.pr"; EXPECT=''; FORBID='';;
  eachfile) FILES="Start.test.goal"; G_Start_test="$(cat "$ROOT/test/app/module/EachFileAction/EachFileAction.test.goal")"; SAME_PR="$ROOT/test/app/module/EachFileAction/.build/eachfileaction.test.pr"; EXPECT=''; FORBID='';;
  folder)  FILES="Start.test.goal api/One.goal api/Two.goal"; G_Start_test="$(cat "$ROOT/test/app/goal/pattern/NamesAFolder/NamesAFolder.test.goal")"; G_api_One="$(cat "$ROOT/test/app/goal/pattern/NamesAFolder/api/One.goal")"; G_api_Two="$(cat "$ROOT/test/app/goal/pattern/NamesAFolder/api/Two.goal")"; SAME_PR="$ROOT/test/app/goal/pattern/NamesAFolder/.build/namesafolder.test.pr"; EXPECT=''; FORBID='';;
  echo)    FILES="Start.goal"; G_Start='Start
- set %message% = "hi"
- write %message% to echo'; EXPECT='output\.write\(.*echo'; FORBID='';;
  early)   FILES="Start.goal"; G_Start='Start
- call Early done=true, write to %got%

Early
- return "early"'; EXPECT='goal\.call\(Name=Early,? .*done'; FORBID='Name=Early done';;
  onerror2) FILES="Start.goal"; G_Start='Start
- call Flaky, on error retry 2 times, on error ignore

Flaky
- return "x"'; EXPECT='on\.error'; FORBID='';;
  askmodel) FILES="Start.goal"; G_Start='Start
- ask the model "Say ok", write to %reply%'; EXPECT='llm\.query'; FORBID='Model=Say';;
  folderpath) FILES="Start.goal tools/Shout.goal"; G_Start='Start
- call tools/Shout'; G_tools_Shout='Shout
- write out "from tools"'; EXPECT='Name=/?tools/Shout'; FORBID='';;
  dropempty) FILES="Start.goal"; G_Start='Start
- read 'lines.txt', write to %text%
- split %text% into lines, drop the empty ones, write to %names%'; EXPECT='Empty=drop'; FORBID='';;
  duration) FILES="Start.test.goal"; G_Start_test="$(cat "$ROOT/test/app/type/duration/DurationPartsAndCompare.test.goal")"; EXPECT='test\.tag'; FORBID='goal\.call\(Name=DurationPartsAndCompare';;
  quotedvar) FILES="Start.goal"; G_Start='Start
- write out "decider key: %!llm.decider.setting.key%"'; EXPECT='output\.write'; FORBID='';;
  bareliteral) FILES="Start.test.goal"; G_Start_test="$(cat "$ROOT/test/app/type/item/BareLiteralJudgedByForm.test.goal")"; SAME_PR="$ROOT/test/app/type/item/.build/bareliteraljudgedbyform.test.pr"; EXPECT=''; FORBID='';;
  *) return 1;;
  esac
}
ALL="remove clear returnit permevent actor llmquery eachfile folder echo early onerror2 askmodel folderpath dropempty duration quotedvar bareliteral"

one() { # <id> <run>
  local id=$1 i=$2 d="$TMP/$1_$2" f var
  SAME_PR=""; caseof "$id" || return
  mkdir -p "$d"; cd "$d" || return
  for f in $FILES; do
    var="G_$(echo "${f%.goal}" | tr '/.' '__')"; mkdir -p "$(dirname "$f")"; printf '%s\n' "${!var}" > "$f"
  done
  app_build "$d" "$d" --app.setting.create=true --build.setting='{"cache":"skip"}' \
      --debug.setting='{"llm":{"user":true,"response":true},"goal":"/system/builder/BuildGoal/Properties","step":3,"length":{"max":2000000}}'
  local pr; pr=$(ls .build/*.pr 2>/dev/null | grep -v '/app.pr' | head -1)
  local u t verdict
  u=$(grep -m4 -E '^\s+(PromptTokens|CompletionTokens|CachedTokens|Cost) = ' err.txt | tr -d ' ' | tr '\n' ' ')
  t=$(grep -m1 'AFTER\]: Step \[3\] of Properties' err.txt | grep -o '([0-9.]* ms)')
  if [ -z "$pr" ]; then
    verdict="NOT-BUILT $(grep -v '^\s*at ' out.txt | tail -2 | tr '\n' ' ' | cut -c1-240)"
    # a build the check refused still wrote a .pr with StepBroken; keep the refusal's text
  else
    { for p in .build/*.pr */.build/*.pr; do [ -f "$p" ] && [ "$(basename "$p")" != app.pr ] && { echo "# $p"; jq -r "$FORMAL" "$p"; }; done; } > formal.txt 2>&1
    local broken; broken=$(jq '[..|objects|select(.key?=="StepBroken")]|length' "$pr" 2>/dev/null | head -1)
    verdict=RIGHT
    local e
    if [ -n "$SAME_PR" ]; then
      diff <(jq -r "$FORMAL" "$SAME_PR") <(jq -r "$FORMAL" "$pr") > diff.txt 2>&1 || verdict=MISS
    fi
    IFS=';' read -ra EX <<< "$EXPECT"; for e in "${EX[@]}"; do [ -n "$e" ] && ! grep -Eq "$e" formal.txt && verdict=MISS; done
    IFS=';' read -ra FB <<< "$FORBID"; for e in "${FB[@]}"; do [ -n "$e" ] && grep -Eq "$e" formal.txt && verdict=MISS; done
    [ "${broken:-0}" != 0 ] && verdict="$verdict(StepBroken=$broken)"
  fi
  # the writer's raw answer and the decider's scores, for a look when it missed
  awk '/^=== LLM RESPONSE ===/{p=1;print "--- answer";next}/^=== END LLM RESPONSE ===/{p=0}p' err.txt > answer.txt 2>/dev/null
  grep -h 'rejected — retrying\|refused' out.txt err.txt 2>/dev/null | cut -c1-400 | sort -u > retry.txt
  grep -m1 -oE '"Role":"user","Content":"([^"\\]|\\.)*' err.txt | sed 's/\\n/\n/g' | grep 'decider:' > decider.txt 2>/dev/null
  echo "$id run $i: $verdict | $(head -c 300 formal.txt 2>/dev/null | tr '\n' ' ' ) | writer=$t $u" > "$TMP/res_${id}_$i.txt"
}
export -f one caseof app_build app_clear
export ALL

IDS=${*:-$ALL}
: > "$TMP/jobs.txt"
for id in $IDS; do for i in $(seq 1 "$RUNS"); do echo "$id $i" >> "$TMP/jobs.txt"; done; done
xargs -a "$TMP/jobs.txt" -P "$JOBS" --process-slot-var=SLOT -L1 bash -c 'one "$0" "$1"'
for f in $(ls "$TMP"/res_*.txt 2>/dev/null | sort -V); do cut -c1-700 "$f"; done
echo
for id in $IDS; do
  n=$(cat "$TMP"/res_${id}_*.txt 2>/dev/null | grep -c ": RIGHT "); t=$(ls "$TMP"/res_${id}_*.txt 2>/dev/null | wc -l); echo "$id: $n/$t right"
done
