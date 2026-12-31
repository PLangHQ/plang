#!/usr/bin/env bash
# What the runtime costs, in one run — and one row in Tools/Bench/record.md. Run it at every review: a sudden change shows.
#
#   Tools/Bench/run.sh                     everything below (~5 min; ~15 with BENCH_REST=300)
#   BENCH_SKIP="build sweep" Tools/Bench/run.sh      leave parts out: build sweep ptest birth request db
#   Choose the parts from the diff: module/db, type/table, a list's rows or a dict's entries -> db; PLang/app code on the birth or request path -> birth request; a csproj, props, targets
#   or dev.sh -> build; tests -> sweep ptest. A package-only diff is `BENCH_SKIP="birth request"` (~4 min), a runtime-path one `BENCH_SKIP="build"` (~3 min).
#   BENCH_REST=300                         rest 300 s before the last heap count (default 0). Needed only when the diff
#                                          touches the store, its pool, or what a request app holds: the sqlite pool lets go on a timer
#   OpenAI: the script unsets OPENAI_API_KEY, `plang --test` leaves the llm tag out, the sweep gets a dummy key
#           (its LLM tests use a counting handler and need only a key string): a run costs nothing.
#   BENCH_LABEL=stage5                     a name beside the commit in the row
#   LOAD_MAX=3                             each measurement waits (≤ 20 min) for the 1-minute load to fall under this
#
# Measured, each started under LOAD_MAX, its load read at the start:
#   birth    a sub app's (made through the door, `new app.@this(path, actor)`) and a root's (as the command line makes it):
#            median time and bytes, birth + dispose
#   request  a request app × 3,000 (born, a goal loaded and run, disposed): time and bytes each, held MB at 0 / 1k / 2k / 3k
#            and after the rest — flat is no leak
#   ptest    `plang --test` from test/: wall time and the pass/fail counts
#   sweep    the C# suites, `./dev.sh test --force`: wall time and the suites red
#   build    the C# build, clean (every project rebuilt) and incremental (one internal file of PLang touched)
#   db       a program's database in a file, through goals read from their .pr (no builder), each beside SQLite alone on a
#            file with the same settings (mode/db; ~40 s): an insert and a select-one step, 10,000 inserts in a loop,
#            synchronous normal and full, `select *` of 100,000 rows (first, all, weight), request apps on one file (one
#            after another, held memory, 100 at once), an app's start with and without a Setup, and a table's csv,
#            `where` and sort, an update step, and a list of 10,000 rows in one step (with and without foreign keys);
#            and a database for each user: a step on one that is open, a new user's first, and what one open holds. Its rows are in tables of their own in record.md. BENCH_REST adds a rest before the last
#            held count here too (the settings store's pools go on a timer)
#   web      BENCH_WEB=1 only, and then nothing else runs: a web server under load (mode/web; ~2 min): a text, a page, a post
#            and a file over http and https by 1, 16, 64 and 256 at a time, then 9,999 connections that say nothing
#
# The row's numbers are read against the noise bands at the top of record.md. The tree is left as found: the
# incremental build touches a file's time, not its text.
set -uo pipefail
unset CreateSymbolicLinksForCopyLocalIfPossible CreateHardLinksForAdditionalFilesIfPossible OPENAI_API_KEY
# tiered PGO's instrumentation allocates by timing: one binary gave 3566 or 3790 KB per root request run to run. Off, bytes repeat.
export DOTNET_TieredPGO=0
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
cd "$repo"
skip=" ${BENCH_SKIP:-} "
[ -n "${BENCH_WEB:-}" ] && skip=" build sweep ptest birth request db "
rest="${BENCH_REST:-0}"
work="$here/results"; mkdir -p "$work"
want() { [[ "$skip" != *" $1 "* ]]; }

# the machine is shared: wait for the load to fall; the highest load a measurement started at goes in the row
maxload=0.00
calm() {
  local waited=0
  while [ "$(cut -d. -f1 /proc/loadavg)" -ge "${LOAD_MAX:-3}" ] && [ $waited -lt 1200 ]; do sleep 15; waited=$((waited + 15)); done
  local l; l=$(cut -d' ' -f1 /proc/loadavg)
  [ "$(( 10#${l/./} ))" -gt "$(( 10#${maxload/./} ))" ] 2>/dev/null && maxload=$l
  load=$l
}
now() { echo $(( $(date +%s%N) / 1000000 )); }
# the end of a single-threaded measurement (birth, request) also reads the load: another session's build started mid-run
# shows in the row (the 1-minute load lags, so it is a floor). Not after a build, the sweep or plang --test: they load
# the machine themselves (~8 on 8 cpus), so an end load there says nothing about a neighbour.
since() { local ms=$(( $(now) - $1 )); printf '%d.%d' $((ms / 1000)) $((ms % 1000 / 100)); }
peek() {
  local l; l=$(cut -d' ' -f1 /proc/loadavg)
  [ "$(( 10#${l/./} ))" -gt "$(( 10#${maxload/./} ))" ] 2>/dev/null && maxload=$l
}
field() { grep -oE "(^| )$2=[^ ]+" <<<"$1" | head -1 | cut -d= -f2; }   # field "<line>" key

DEVFLAGS=(-p:Configuration=Debug -p:RunAnalyzers=false -v:q -nologo)
row_build_clean="-"; row_build_incr="-"
if want build; then
  # clean: every project's outputs removed (not timed), then dev.sh's build, from nothing, is the number
  for f in PLang.Generators/*.csproj PLang/*.csproj PLang.Tests/*/PLang.Tests.*.csproj PlangConsole/PLangConsole.csproj; do
    dotnet msbuild "$f" -t:Clean "${DEVFLAGS[@]}" > /dev/null 2>&1
  done
  calm; t=$(now)
  ./dev.sh build > "$work/last-build-clean.log" 2>&1
  [ $? -eq 0 ] && row_build_clean="$(since "$t") s" || row_build_clean="FAILED"
  # one internal file's time moves; PLang compiles again, what is built on its public surface does not
  touch "$repo/PLang/app/test/timing/this.cs"
  calm; t=$(now)
  ./dev.sh build > "$work/last-build-incr.log" 2>&1
  [ $? -eq 0 ] && row_build_incr="$(since "$t") s" || row_build_incr="FAILED"
fi

# the tool, built Release once (after the build above: the Debug build is what the sweep and plang --test run)
bench="$here/bin/Release/net10.0/PLang.Tests.Bench"
if want birth || want request || want db || [ -n "${BENCH_WEB:-}" ]; then
  dotnet build "$here/Bench.csproj" -c Release -v:q -nologo > "$work/last-bench-build.log" 2>&1 || { echo "Bench did not build — $work/last-bench-build.log"; exit 1; }
fi
export BENCH_ROOT="$repo/test"

b_sub="-"; b_root="-"; r_sub="-"; r_root="-"; h_sub="-"; h_root="-"
if want birth; then
  for m in child root; do
    calm; out=$("$bench" birth $m 2>"$work/last-birth.err" < /dev/null | tail -1)
    v="$(field "$out" ms) ms, $(field "$out" kb) KB"
    [ $m = child ] && b_sub="$v" || b_root="$v"
    peek
  done
fi
if want request; then
  for m in child root; do
    calm; out=$(BENCH_REST=$rest "$bench" request $m 2>"$work/last-request.err" < /dev/null | tail -1)
    v="$(field "$out" ms) ms, $(field "$out" kb) KB"; held="$(field "$out" held)"
    held="${held//>/ → }"; [ "$(field "$out" failed)" = 0 ] || held="$held (failed $(field "$out" failed))"
    if [ $m = child ]; then r_sub="$v"; h_sub="$held"; else r_root="$v"; h_root="$held"; fi
    peek
  done
fi

d_load=""
if want db; then
  calm; d_load=$load
  d_out=$(BENCH_REST=$rest "$bench" db root 2>"$work/last-db.err" < /dev/null) || echo "db FAILED — $work/last-db.err"
  peek
fi
# cells <key>...: each key's value of the db part as a cell, its parts divided by " / "
cells() {
  local k v row=""
  for k in "$@"; do
    v="$(field "$d_out" "$k")"; v="${v//_/ }"; v="${v//\// / }"; row="$row ${v:--} |"
  done
  echo "$row"
}

w_load=""
if [ -n "${BENCH_WEB:-}" ]; then
  calm; w_load=$load
  d_out=$("$bench" web 2>"$work/last-web.err" < /dev/null) || echo "web FAILED — $work/last-web.err"
fi

p_test="-"
if want ptest; then
  calm; t=$(now)
  (cd test && ../PlangConsole/bin/Debug/net10.0/plang --test '--test.setting.exclude=["llm"]' < /dev/null > "$work/last-ptest.log" 2>&1)
  w=$(since "$t")
  c() { grep -aEc "^  \[$1\]" "$work/last-ptest.log"; }
  p_test="$w s ($(c Pass) pass, $(c Fail) fail)"
fi

s_sweep="-"
if want sweep; then
  calm; t=$(now)
  OPENAI_API_KEY=sk-bench-no-spend ./dev.sh test --force > "$work/last-sweep.log" 2>&1
  red=$(grep -aE '^=== .* FAILED' "$work/last-sweep.log" | grep -aoE '^=== [A-Za-z]+' | cut -c5- | tr '\n' ',' )
  red="${red%,}"
  s_sweep="$(since "$t") s (red: ${red:-none})"
fi

# under <marker> <row>: the row goes in under its table's marker, newest first
record="${BENCH_RECORD:-$here/record.md}"
under() {
  local n; n=$(grep -n "^<!-- $1 -->" "$record" | head -1 | cut -d: -f1)
  { head -n "$n" "$record"; echo "$2"; tail -n +$((n + 1)) "$record"; } > "$record.new" && mv "$record.new" "$record"
  echo "$2"
}
branch=$(git branch --show-current); commit=$(git rev-parse --short HEAD)
dirty=""; [ -n "$(git status --porcelain --untracked-files=no -- PLang PlangConsole PLang.Generators os | head -1)" ] && dirty="+dirty"
label="${BENCH_LABEL:-}"
who="| $(date -u +%F) | $branch | $commit$dirty${label:+ ($label)}"
if [ -n "$d_load" ]; then
  under "db steps"    "$who | $d_load |$(cells insert novalue written one loop normal full)"
  under "db select"   "$who | $d_load |$(cells first firstgoal all weigh)"
  under "db requests" "$who | $d_load |$(cells request bare held bareheld atonce bareatonce)"
  under "db starts"   "$who | $d_load |$(cells setupfirst setupafter barefirst bareafter)"
  under "db table"    "$who | $d_load |$(cells csv where sort seconds)"
  under "db lists"    "$who | $d_load |$(cells update listed keyed)"
  under "db sources"  "$who | $d_load |$(cells userinsert userone deep firstread firstwrite open again)"
fi
if [ -n "$w_load" ]; then
  for ask in text page post file; do
    under "web asked" "$who | $w_load | $ask |$(cells ${ask}_http_1 ${ask}_http_16 ${ask}_http_64 ${ask}_http_256 ${ask}_https_1 ${ask}_https_16 ${ask}_https_64 ${ask}_https_256)"
  done
  under "web silent" "$who | $w_load |$(cells silent_http silent_https seconds)"
fi
if want birth || want request || want ptest || want sweep || want build; then
  under rows "$who | $maxload | $b_sub | $b_root | $r_sub | $r_root | $h_sub | $h_root | $p_test | $s_sweep | $row_build_clean | $row_build_incr |"
fi
