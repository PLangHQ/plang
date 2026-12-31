# Speed record

**Rows are compared only within one machine.** Each row names its machine and CPU (set it in `BENCH_LABEL`); a row that
names none is from the codeanalyzer box (Intel Core i7-8665U). The parent's row, the lowest row and the bands are all
read on one machine.

What the runtime costs, one row per run of `Tools/Bench/run.sh`, newest first. Run it at every review and add the row:
a number outside its band below is a change, not noise.

```
Tools/Bench/run.sh                    # everything; ~5 min. Choose the parts from the diff (see run.sh's header); a package-only diff is BENCH_SKIP="birth request"
BENCH_REST=300 Tools/Bench/run.sh     # + the two 300 s rests: only when the diff touches the store, its pool, or what a request app holds (the "after the rest" held MB is 0 → the last reading otherwise)
BENCH_SKIP="build sweep" Tools/Bench/run.sh        # leave parts out: build sweep ptest birth request
BENCH_LABEL=my-branch-tip Tools/Bench/run.sh
```

Each measurement waits for the 1-minute load to fall under 3, and the row's **load** is the highest load seen at the
start or the end of any measurement. A row with load over 3 means a wait timed out or a neighbour's build started
mid-run: read it against the bands with that in mind (one Debug request at load 13.7 took 40 ms where the same one at
load 1.5 took 20; a clean build at end load 2.9 took 168 s once, 49–54 s otherwise: the 1-minute load lags, so even a
low load beside a slow row means "run it again").

## Noise bands

How far two runs at the same load differ, from the runs on `fast-apps` (stage 3b, stage 5, three rounds each, 8 cpus,
load 1–3). A difference inside the band is noise; outside it is a change worth a look.

**Tiered PGO (2026-10-28):** with the runtime's default, the same binary gave a root request of 3566 or 3790 KB, run to
run (22 ms or 55 ms beside it); with `DOTNET_TieredPGO=0` or `DOTNET_TieredCompilation=0` it gave 3829 KB every time. The
extra bytes are the runtime's instrumentation, not the code. `run.sh` sets `DOTNET_TieredPGO=0` from here on; rows before
it may sit in either mode (root request 3555–3841), so compare a row before it only by its birth columns.

**Server GC (2026-12-28, branch `last-answer`):** the C# test projects run with server GC
(`PLang.Tests/Directory.Build.props`) from this branch on: a third off Modules' time, for more memory. A **sweep** time
from here on isn't compared with a row before it. It is the test projects' setting only; the other columns are as before.

| Number | Band (two runs, load < 3) | From |
|---|---|---|
| Sub app birth, ms | ±0.02 ms (0.14–0.16) | 6 Release rounds |
| Sub app birth, KB | ±2 KB (53/53, 55/55) | pairs of one commit, tiered PGO off |
| Root birth, ms | ±1.5 ms (18.4–20.5) | 9 Release rounds |
| Root birth, KB | ±25 KB (2,201/2,201, 2,214/2,219, 2,263/2,264; one commit read 2,202 and 2,225) | pairs of one commit, tiered PGO off |
| Sub request app, ms each | ±0.15 ms (1.99–2.30) | 6 Release rounds |
| Sub request app, KB each | ±3 KB (243/245, 244/245, 244/246) | pairs of one commit, tiered PGO off |
| Root request app, ms each | ±1 ms (17.2–18.3) | 6 Release rounds |
| Root request app, KB each | ±3 KB (4,043/4,043, 4,080/4,080, 4,037/4,039, 4,080/4,081) | pairs of one commit, tiered PGO off |
| Held MB, 0 / 1k / 2k / 3k | ±0.1 MB each; **flat means the last three within 0.2 MB** | 9 runs |
| Held MB after the rest | ±0.2 MB (root 1.7–1.8, sub 2.6) | 2 runs |
| `plang --test`, s | ±0.5 s (4.7–5.6); the coder saw 5.0–5.4 at load ~12 | 3 rounds |
| C# sweep, s | **±7 s** (40.6, 41.6, 54.7: 14 s apart at one load, in Modules and Runtime) | 3 rounds |
| C# build, clean, s | **±10 s when the machine is quiet** (33.8, 33.8, 47.5, 48.7, 53.5, 53.8 over 8 runs on 2 tips); two runs took 93 and 168 s with another session's compiler running beside them. A clean build is the number most hurt by a neighbour: a clean build above 60 s with `VBCSCompiler` busy elsewhere (`ps`) is the neighbour, run it again. | 8 runs |
| C# build, incremental, s | ±2 s (9.5, 10.1, 10.6, 11.6, 12.6, 13.8; 14.9 and 22.7 once each, with a neighbour) | 8 runs |

**Compare a byte column twice:** with the parent's row, and with the lowest row on record, since small steps add up. The
lowest with tiered PGO off (2026-12-25):

| Number | Lowest | Row |
|---|---|---|
| Sub app birth, KB | 51 | b60c9e301, 57c559f77 |
| Root birth, KB | 2,163 | 57c559f77 |
| Sub request app, KB each | 235 | c39d37d0c |
| Root request app, KB each | 3,597 | 615f8a5b2 |

The sweep's red suites and `plang --test`'s counts are not noisy: they are a name, and any new name is a regression
(at stage 5 the sweep's 6 red are `Wire`'s, the same names as at stage 0; `plang --test` fails
`/app/type/item/BareLiteralJudgedByForm.test.goal`, 3 stale, 1 skipped).

A sub app is one made through the door, `new app.@this(path, actor)`, as a server makes a request's; a root is one as the
command line makes it, `new app.@this(path)`. Times are the median of 100 births (birth + dispose), bytes allocated
per birth + dispose; a request app is born, a goal loaded and run, disposed, × 3,000, Release.

## Rows, db

A program's database in a **file** (`mode/db`, from 2026-12-30), its goals read from their `.pr` as a program's are (made
in C#, so no builder), each beside SQLite alone on a file with the same settings (WAL, `synchronous=normal`, foreign keys
on, statements kept). A cell with ` / ` is plang's first and SQLite's last. The part takes ~40 s; no key, no network; its
folders are under `results/` and are removed. `BENCH_DB=step|request|start|table` runs one part of the binary alone.

**What each column is.**

- *Insert, one by id*: **step** (100 such steps in a goal, each step's share) / **connection** (the same SQL asked of
  `connection.Run`, one taken each time: no action) / **SQLite**. The step's insert has four values from variables.
- *No `Value`*, *written*: the insert step with its values in the SQL, and with the four values written in the step.
  Step − no `Value` is what `Value` costs; step − written is what the four `%variables%` cost.
- *Loop*: 10,000 inserts, `foreach` over a list. *Normal*, *full*: one insert step's time by `%!db.setting.synchronous%`.
- *First row*: `select *` of 100,000, until its `write out` of the first row arrives / SQLite's first step. *Goal*: the same
  two-step goal to its end, which reads every row that was never asked for. *All*: the select and a `foreach` that sets a
  variable from each row / every row kept and one column read. *Weigh*: held after *All* / SQLite's arrays.
- *Request*: a sub app born, a goal loaded and run (a select by id and an insert), disposed, 3,000 of them on one file, **not
  in test mode** / the two statements alone. *Bare*: the same with one `set` step. *Held*: MB at 0 / 1k / 2k / 3k, and after
  `BENCH_REST`. *At once*: 100 requests at once, 20 waves: a second, the 99th percentile, how many failed / SQLite on one
  connection behind a lock.
- *Start*: an app made, started and disposed (`plang` in its folder): the first with no `.data`, and each after; with 20
  steps in `Setup` (5 `create`, 15 `insert`) / SQLite opening a file and doing the 20, each saved with a mark; and with no
  `Setup`.

### Noise bands, db

Six runs on one commit, planghost (i5-11300H, 8 cpus), load under 3. A difference inside the band is noise.

| Number | Band | Six runs read |
|---|---|---|
| Insert, a step | ±4 us; bytes exact (41.0 KB) | 81.7–83.9 |
| Insert, connection / SQLite | ±0.5 us; bytes exact | 9.2–9.6 / 5.3–5.7 |
| No `Value` / written | ±1 us / ±4 us; bytes ±0.1 KB | 19.7–20.9 / 55.4–57.9 |
| One by id, step / connection / SQLite | ±3 us (once 42.6) / ±0.3 / ±0.1; bytes exact | 35.3–42.6 / 4.1–4.5 / 2.0–2.1 |
| Loop, plang / SQLite | ±30 ms / ±5 ms; bytes ±1 MB | 906–918 / 92–98 |
| Insert, normal / full | ±5 us / **±60 us, the disk's** (SQLite alone ±40 us) | 91.4–92.3 / 417–496 |
| First row, plang | ±8 us; bytes exact | 227–236 |
| Goal that reads the first | ±10 ms; bytes exact | 101–113 |
| All, plang / SQLite | ±40 ms / ±8 ms; bytes exact | 1297–1341 / 97–108 |
| Weigh | exact | 20.6 / 26.1–26.2 MB |
| Request / bare | ±10 us; bytes ±3 KB (bare reads 218.0 or 220.4) | 698–707 / 524–532 |
| Held, at each count | ±0.1 MB | 3.2 → 4.5 → 5.8 → 7.1 |
| Held, slope above bare's | ±0.1 MB per 1,000 | 0.0 |
| At once, a second | ±200 (once 2,393) | 3,544–3,710 |
| At once, p99 | **no finding under 2x**: 10–20 ms (once 64); bare 3–20 | |
| At once, SQLite | ±5,000 a second; p99 ±0.4 ms | 35,800–40,200 (44,100 in a later run) |
| Failed | **any is a finding** | 0 |
| Setup, first / after | ±2 ms; **bytes ±0.8 MB** | 36.4–39.9 / 16.1–19.2 ms |
| No Setup, first / after | ±2 ms; bytes ±0.5 MB | 20.5–23.1 / 14.7–16.9 ms |
| SQLite's starts | ±0.3 ms / ±5 us | 3.9–4.2 ms / 170–174 us |
| csv / where / sort | ±1 ms / ±1.5 ms / ±3 ms | 5.0–6.3 / 18.4–19.8 / 51.3–54.7 |
| The part's seconds | ±3 s | 39–40 |

**Held memory in the request part grows ~1.3 MB per 1,000 requests, with and without a database step, and is not the
database's.** Each app's settings store has its own connection string (`app/store/sqlite/this.cs`, `?store=<name>`), and
`Microsoft.Data.Sqlite` keeps a pool for each until its own timer, minutes later: with `BENCH_REST=420` the 7.0 MB fell to
2.8. A test-mode app doesn't open one, so the `request` part above never showed it. It is older than the database: the
runtime2 base of `db-stage1` (8b03d0c29) grows the same with a request app outside test mode (1.5 → 3.1 → 4.3 → 5.4 MB). What blocks a review here is *Held*'s
slope above *Bare*'s, or a count after the rest that stays up.

### Steps

| Date | Branch | Commit | Load | Insert: step / connection / SQLite | No `Value` | Written | One by id: step / connection / SQLite | Loop, 10,000 | Insert, normal | Insert, full |
|---|---|---|---|---|---|---|---|---|---|---|
<!-- db steps -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 89.1 us, 38.8 KB / 11.7 us, 1.2 KB / 5.8 us, 3 B | 23.0 us, 5.3 KB | 63.8 us, 20.2 KB | 38.5 us, 14.8 KB / 4.3 us, 2.0 KB / 2.1 us, 267 B | 979.3 ms, 401.6 MB / 92.8 ms, 264 B | 95.1 us / 6.0 us | 454.4 us / 296.9 us |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 90.1 us, 38.8 KB / 12.0 us, 1.2 KB / 5.5 us, 3 B | 22.9 us, 5.3 KB | 57.1 us, 20.2 KB | 39.0 us, 14.8 KB / 4.9 us, 2.0 KB / 2.1 us, 267 B | 983.7 ms, 401.6 MB / 91.8 ms, 264 B | 94.3 us / 5.9 us | 482.0 us / 330.2 us |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 90.5 us, 38.8 KB / 11.2 us, 1.2 KB / 5.6 us, 3 B | 22.7 us, 5.3 KB | 64.2 us, 20.2 KB | 45.5 us, 14.8 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 986.0 ms, 401.6 MB / 94.1 ms, 264 B | 95.1 us / 5.9 us | 454.9 us / 282.8 us |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 90.1 us, 38.8 KB / 11.2 us, 1.2 KB / 5.8 us, 3 B | 23.4 us, 5.3 KB | 64.1 us, 20.2 KB | 39.0 us, 14.8 KB / 4.4 us, 2.0 KB / 2.0 us, 267 B | 966.3 ms, 401.6 MB / 95.2 ms, 264 B | 94.3 us / 5.9 us | 446.2 us / 301.7 us |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 84.5 us, 38.7 KB / 10.9 us, 1.2 KB / 5.4 us, 3 B | 22.4 us, 5.2 KB | 60.5 us, 20.2 KB | 37.6 us, 14.8 KB / 4.3 us, 2.0 KB / 2.1 us, 267 B | 936.3 ms, 401.3 MB / 93.2 ms, 264 B | 89.6 us / 5.3 us | 396.9 us / 353.7 us |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 89.1 us, 38.8 KB / 11.8 us, 1.2 KB / 5.8 us, 3 B | 22.3 us, 5.3 KB | 55.2 us, 20.2 KB | 38.3 us, 14.8 KB / 4.6 us, 2.0 KB / 2.1 us, 267 B | 980.2 ms, 401.6 MB / 96.7 ms, 264 B | 94.6 us / 5.9 us | 465.9 us / 304.6 us |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 91.5 us, 40.6 KB / 11.3 us, 1.3 KB / 5.8 us, 3 B | 23.5 us, 5.8 KB | 63.0 us, 20.7 KB | 38.8 us, 15.5 KB / 4.5 us, 2.0 KB / 2.0 us, 267 B | 1003.5 ms, 417.5 MB / 96.0 ms, 264 B | 92.3 us / 5.8 us | 481.5 us / 320.8 us |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 90.0 us, 40.6 KB / 11.2 us, 1.3 KB / 5.8 us, 3 B | 23.1 us, 5.8 KB | 57.5 us, 20.7 KB | 37.8 us, 15.5 KB / 4.5 us, 2.0 KB / 2.2 us, 267 B | 978.7 ms, 417.5 MB / 95.3 ms, 264 B | 98.3 us / 5.5 us | 448.4 us / 282.3 us |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 92.7 us, 40.6 KB / 18.5 us, 1.3 KB / 5.5 us, 3 B | 22.8 us, 5.8 KB | 63.1 us, 20.7 KB | 38.2 us, 15.5 KB / 4.7 us, 2.0 KB / 2.1 us, 267 B | 998.5 ms, 417.5 MB / 97.9 ms, 264 B | 100.7 us / 5.7 us | 412.0 us / 331.7 us |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 91.2 us, 40.5 KB / 11.7 us, 1.3 KB / 5.8 us, 3 B | 22.6 us, 5.8 KB | 62.8 us, 20.6 KB | 38.3 us, 15.5 KB / 4.6 us, 2.0 KB / 2.1 us, 267 B | 978.8 ms, 416.9 MB / 94.9 ms, 264 B | 99.0 us / 5.5 us | 518.8 us / 306.1 us |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 93.2 us, 40.8 KB / 11.8 us, 1.3 KB / 5.8 us, 3 B | 23.6 us, 6.0 KB | 64.6 us, 20.9 KB | 39.4 us, 15.7 KB / 4.7 us, 2.0 KB / 2.1 us, 267 B | 1005.6 ms, 419.3 MB / 99.1 ms, 264 B | 102.8 us / 5.3 us | 502.7 us / 309.8 us |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 92.4 us, 40.8 KB / 11.4 us, 1.3 KB / 5.7 us, 3 B | 23.5 us, 6.0 KB | 63.8 us, 20.9 KB | 38.6 us, 15.7 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 993.8 ms, 419.3 MB / 96.1 ms, 264 B | 99.3 us / 5.5 us | 448.8 us / 346.8 us |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 87.3 us, 40.6 KB / 9.4 us, 1.3 KB / 5.9 us, 3 B | 20.3 us, 5.8 KB | 52.9 us, 20.7 KB | 38.2 us, 15.5 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 962.3 ms, 417.5 MB / 95.7 ms, 264 B | 97.1 us / 5.8 us | 503.8 us / 351.9 us |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 86.4 us, 40.6 KB / 9.7 us, 1.3 KB / 5.6 us, 3 B | 21.5 us, 5.8 KB | 60.2 us, 20.7 KB | 39.7 us, 15.5 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 964.0 ms, 417.5 MB / 97.1 ms, 264 B | 90.0 us / 5.5 us | 466.0 us / 257.8 us |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 86.4 us, 40.6 KB / 9.6 us, 1.3 KB / 5.7 us, 3 B | 19.8 us, 5.8 KB | 59.9 us, 20.7 KB | 38.6 us, 15.5 KB / 4.4 us, 2.0 KB / 2.1 us, 267 B | 955.4 ms, 417.5 MB / 91.9 ms, 264 B | 95.4 us / 5.6 us | 403.6 us / 286.6 us |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 88.0 us, 40.6 KB / 9.4 us, 1.3 KB / 5.4 us, 3 B | 23.5 us, 5.8 KB | 59.4 us, 20.7 KB | 38.0 us, 15.5 KB / 4.4 us, 2.0 KB / 2.1 us, 267 B | 952.8 ms, 417.5 MB / 93.6 ms, 264 B | 96.4 us / 5.9 us | 488.6 us / 300.7 us |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 86.4 us, 40.5 KB / 10.2 us, 1.3 KB / 5.6 us, 3 B | 20.5 us, 5.8 KB | 59.3 us, 20.6 KB | 38.4 us, 15.5 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 954.7 ms, 416.9 MB / 93.6 ms, 264 B | 95.5 us / 5.4 us | 429.7 us / 316.1 us |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 1.81 | 85.6 us, 40.6 KB / 8.4 us, 1.3 KB / 5.4 us, 3 B | 20.7 us, 5.9 KB | 59.9 us, 20.7 KB | 38.4 us, 15.6 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 950.0 ms, 417.8 MB / 93.5 ms, 264 B | 94.9 us / 5.9 us | 426.7 us / 310.4 us |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 1.92 | 84.5 us, 40.6 KB / 9.3 us, 1.3 KB / 5.4 us, 3 B | 20.3 us, 5.8 KB | 58.2 us, 20.7 KB | 35.5 us, 15.6 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 941.4 ms, 417.6 MB / 92.9 ms, 264 B | 93.6 us / 5.7 us | 418.0 us / 293.3 us |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 1.88 | 85.3 us, 40.6 KB / 10.2 us, 1.3 KB / 5.7 us, 3 B | 20.6 us, 5.8 KB | 57.7 us, 20.8 KB | 35.9 us, 15.6 KB / 4.4 us, 2.0 KB / 2.1 us, 267 B | 943.3 ms, 418.3 MB / 97.5 ms, 264 B | 93.6 us / 5.5 us | 473.9 us / 280.5 us |
| 2026-12-30 | db-stage1 | 461bb9aae (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v17) | 2.88 | 85.2 us, 40.8 KB / 9.7 us, 1.3 KB / 5.8 us, 3 B | 19.6 us, 5.9 KB | 59.2 us, 21.0 KB | 36.1 us, 15.9 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 946.4 ms, 420.2 MB / 100.2 ms, 264 B | 95.2 us / 5.5 us | 436.1 us / 314.9 us |
| 2026-12-30 | db-stage1 | cee4f4780 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v16) | 2.45 | 87.7 us, 41.4 KB / 10.0 us, 1.3 KB / 5.4 us, 3 B | 21.3 us, 6.5 KB | 60.3 us, 21.5 KB | 36.6 us, 15.9 KB / 4.3 us, 2.0 KB / 2.2 us, 267 B | 957.4 ms, 425.3 MB / 95.1 ms, 264 B | 95.9 us / 5.3 us | 443.1 us / 283.0 us |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 1.90 | 84.3 us, 40.7 KB / 12.4 us, 1.3 KB / 5.6 us, 3 B | 22.6 us, 5.9 KB | 57.9 us, 20.8 KB | 36.2 us, 15.9 KB / 4.4 us, 2.0 KB / 2.1 us, 267 B | 949.7 ms, 418.8 MB / 92.6 ms, 264 B | 93.6 us / 7.6 us | 489.8 us / 333.7 us |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.21 | 83.9 us, 41.0 KB / 9.3 us, 1.3 KB / 5.6 us, 3 B | 19.9 us, 6.1 KB | 56.0 us, 21.2 KB | 35.4 us, 15.9 KB / 4.3 us, 2.0 KB / 2.0 us, 267 B | 916.7 ms, 422.1 MB / 91.8 ms, 264 B | 91.7 us / 5.4 us | 443.5 us / 263.5 us |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.26 | 82.2 us, 41.0 KB / 9.2 us, 1.3 KB / 5.5 us, 3 B | 19.8 us, 6.1 KB | 57.9 us, 21.2 KB | 36.1 us, 15.9 KB / 4.5 us, 2.0 KB / 2.1 us, 267 B | 910.8 ms, 422.1 MB / 97.8 ms, 264 B | 91.9 us / 5.4 us | 417.1 us / 308.9 us |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.23 | 82.6 us, 41.0 KB / 9.3 us, 1.3 KB / 5.3 us, 3 B | 20.3 us, 6.1 KB | 56.4 us, 21.1 KB | 35.3 us, 15.9 KB / 4.2 us, 2.0 KB / 2.0 us, 267 B | 914.9 ms, 421.5 MB / 93.2 ms, 264 B | 91.6 us / 5.3 us | 467.2 us / 294.1 us |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.96 | 83.3 us, 41.0 KB / 9.6 us, 1.3 KB / 5.3 us, 3 B | 19.9 us, 6.1 KB | 55.9 us, 21.2 KB | 35.5 us, 15.9 KB / 4.1 us, 2.0 KB / 2.1 us, 267 B | 917.9 ms, 422.1 MB / 93.6 ms, 264 B | 92.3 us / 5.6 us | 478.5 us / 301.1 us |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.93 | 82.1 us, 41.0 KB / 9.4 us, 1.3 KB / 5.5 us, 3 B | 20.9 us, 6.1 KB | 55.4 us, 21.1 KB | 42.6 us, 15.9 KB / 4.2 us, 2.0 KB / 2.1 us, 267 B | 913.0 ms, 421.5 MB / 97.4 ms, 264 B | 91.4 us / 5.3 us | 425.1 us / 315.2 us |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.86 | 81.7 us, 41.0 KB / 9.6 us, 1.3 KB / 5.7 us, 3 B | 19.7 us, 6.1 KB | 56.9 us, 21.2 KB | 36.3 us, 15.9 KB / 4.4 us, 2.0 KB / 2.1 us, 267 B | 906.4 ms, 422.1 MB / 95.0 ms, 264 B | 91.4 us / 5.3 us | 495.7 us / 279.1 us |

### `select *` of 100,000 rows

| Date | Branch | Commit | Load | First row | Goal that reads the first | All | Weigh |
|---|---|---|---|---|---|---|---|
<!-- db select -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 242.2 us, 16.4 KB / 2.1 us, 520 B | 113.6 ms, 21.9 MB | 1315.7 ms, 748.2 MB / 103.8 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 243.5 us, 16.4 KB / 2.3 us, 520 B | 112.8 ms, 21.9 MB | 1319.5 ms, 748.2 MB / 96.8 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 239.9 us, 16.4 KB / 2.2 us, 520 B | 114.9 ms, 21.9 MB | 1315.8 ms, 748.2 MB / 103.5 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 232.8 us, 16.4 KB / 2.1 us, 520 B | 124.2 ms, 21.9 MB | 1290.9 ms, 748.2 MB / 100.9 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 235.8 us, 16.4 KB / 2.1 us, 520 B | 113.3 ms, 21.9 MB | 1346.9 ms, 747.4 MB / 95.0 ms, 27.2 MB | 20.5 MB / 26.1 MB |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 241.5 us, 16.4 KB / 2.2 us, 520 B | 125.6 ms, 21.9 MB | 1290.9 ms, 748.2 MB / 102.0 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 228.5 us, 17.7 KB / 2.1 us, 520 B | 110.5 ms, 21.9 MB | 1332.7 ms, 778.7 MB / 94.7 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 234.0 us, 17.7 KB / 2.2 us, 520 B | 108.0 ms, 21.9 MB | 1296.1 ms, 778.7 MB / 97.2 ms, 27.2 MB | 20.5 MB / 26.1 MB |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 236.3 us, 17.7 KB / 2.1 us, 520 B | 110.0 ms, 21.9 MB | 1305.3 ms, 778.7 MB / 96.2 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 235.5 us, 17.7 KB / 2.1 us, 520 B | 111.2 ms, 21.9 MB | 1291.8 ms, 778.7 MB / 98.4 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 238.3 us, 17.8 KB / 2.1 us, 520 B | 111.6 ms, 21.9 MB | 1315.1 ms, 778.7 MB / 103.3 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 240.6 us, 17.8 KB / 2.2 us, 520 B | 110.9 ms, 21.9 MB | 1329.5 ms, 778.7 MB / 94.4 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 236.8 us, 17.7 KB / 2.2 us, 520 B | 111.1 ms, 21.9 MB | 1321.4 ms, 778.7 MB / 100.3 ms, 27.2 MB | 20.4 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 232.6 us, 17.7 KB / 2.2 us, 520 B | 108.4 ms, 21.9 MB | 1326.5 ms, 778.7 MB / 100.8 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 238.8 us, 17.7 KB / 2.1 us, 520 B | 108.0 ms, 21.9 MB | 1346.2 ms, 778.7 MB / 103.2 ms, 27.2 MB | 20.4 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 230.6 us, 17.7 KB / 2.2 us, 520 B | 123.9 ms, 21.9 MB | 1273.9 ms, 778.7 MB / 110.1 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 233.3 us, 17.7 KB / 2.1 us, 520 B | 108.2 ms, 21.9 MB | 1367.3 ms, 778.7 MB / 102.0 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 1.81 | 235.8 us, 17.8 KB / 2.2 us, 520 B | 111.5 ms, 21.9 MB | 1321.5 ms, 778.7 MB / 99.1 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 1.92 | 232.5 us, 17.8 KB / 2.2 us, 520 B | 104.2 ms, 21.9 MB | 1330.6 ms, 780.2 MB / 104.5 ms, 27.2 MB | 20.6 MB / 26.1 MB |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 1.88 | 230.1 us, 17.8 KB / 2.1 us, 520 B | 102.5 ms, 21.9 MB | 1337.3 ms, 780.2 MB / 112.8 ms, 27.2 MB | 20.6 MB / 26.1 MB |
| 2026-12-30 | db-stage1 | 461bb9aae (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v17) | 2.88 | 230.2 us, 18.3 KB / 2.1 us, 520 B | 105.2 ms, 21.9 MB | 1304.4 ms, 803.1 MB / 103.4 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | cee4f4780 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v16) | 2.45 | 235.6 us, 18.3 KB / 2.4 us, 520 B | 115.4 ms, 21.9 MB | 1365.3 ms, 803.1 MB / 106.4 ms, 27.2 MB | 20.5 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 1.90 | 230.7 us, 18.3 KB / 2.2 us, 520 B | 105.3 ms, 21.9 MB | 1312.1 ms, 803.1 MB / 98.6 ms, 27.2 MB | 20.6 MB / 26.1 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.21 | 233.0 us, 18.2 KB / 2.1 us, 520 B | 111.5 ms, 21.9 MB | 1339.1 ms, 803.1 MB / 101.8 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.26 | 230.4 us, 18.2 KB / 2.1 us, 520 B | 112.9 ms, 21.9 MB | 1296.9 ms, 803.1 MB / 107.4 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.23 | 226.8 us, 18.2 KB / 2.1 us, 520 B | 104.5 ms, 21.9 MB | 1333.7 ms, 803.1 MB / 97.3 ms, 27.2 MB | 20.6 MB / 26.1 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.96 | 233.2 us, 18.2 KB / 2.1 us, 520 B | 102.8 ms, 21.9 MB | 1326.2 ms, 803.1 MB / 102.6 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.93 | 235.6 us, 18.2 KB / 2.2 us, 520 B | 108.4 ms, 21.9 MB | 1332.2 ms, 803.1 MB / 105.9 ms, 27.2 MB | 20.6 MB / 26.2 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.86 | 233.0 us, 18.2 KB / 2.1 us, 520 B | 100.7 ms, 21.9 MB | 1340.6 ms, 803.1 MB / 107.7 ms, 27.2 MB | 20.6 MB / 26.1 MB |

### Request apps on one file

| Date | Branch | Commit | Load | Request | Bare | Held (MB) | Held, bare | At once | At once, bare |
|---|---|---|---|---|---|---|---|---|---|
<!-- db requests -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 711.3 us, 209.5 KB / 11.4 us, 263 B | 519.6 us, 184.8 KB | 3.2 → 4.5 → 5.8 → 7.0 | 7.2 → 8.6 → 9.8 → 11.1 | 3719 a second, p99 12.3 ms, 0 failed / 39763 a second, p99 1.8 ms, 0 failed | 4492 a second, p99 4.0 ms, 0 failed |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 712.3 us, 209.8 KB / 11.8 us, 263 B | 518.5 us, 182.5 KB | 3.2 → 4.5 → 5.8 → 7.0 | 7.2 → 8.6 → 9.8 → 11.1 | 3684 a second, p99 13.5 ms, 0 failed / 40098 a second, p99 2.1 ms, 0 failed | 4663 a second, p99 3.2 ms, 0 failed |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 711.2 us, 209.8 KB / 12.4 us, 263 B | 516.6 us, 182.5 KB | 3.2 → 4.5 → 5.8 → 7.0 | 7.2 → 8.6 → 9.8 → 11.1 | 3745 a second, p99 9.3 ms, 0 failed / 40096 a second, p99 1.8 ms, 0 failed | 4575 a second, p99 3.3 ms, 0 failed |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 713.8 us, 209.8 KB / 19.2 us, 263 B | 516.6 us, 182.5 KB | 3.2 → 4.5 → 5.8 → 7.0 | 7.3 → 8.6 → 9.8 → 11.1 | 3154 a second, p99 27.4 ms, 0 failed / 36495 a second, p99 10.8 ms, 0 failed | 4340 a second, p99 13.1 ms, 0 failed |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 714.7 us, 209.2 KB / 12.3 us, 263 B | 516.9 us, 184.6 KB | 3.2 → 4.4 → 5.7 → 7.0 | 7.2 → 8.6 → 9.8 → 11.0 | 3601 a second, p99 24.1 ms, 0 failed / 35699 a second, p99 10.5 ms, 0 failed | 4213 a second, p99 14.9 ms, 0 failed |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 706.5 us, 209.8 KB / 12.1 us, 263 B | 517.5 us, 182.5 KB | 3.2 → 4.5 → 5.8 → 7.0 | 7.2 → 8.6 → 9.8 → 11.1 | 1765 a second, p99 66.3 ms, 0 failed / 37240 a second, p99 1.9 ms, 0 failed | 4421 a second, p99 9.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 718.6 us, 245.8 KB / 12.1 us, 263 B | 531.7 us, 220.5 KB | 3.4 → 4.6 → 5.9 → 7.2 | 7.4 → 8.8 → 10.0 → 11.2 | 2422 a second, p99 72.0 ms, 0 failed / 37320 a second, p99 10.5 ms, 0 failed | 3691 a second, p99 15.8 ms, 0 failed |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 732.5 us, 246.3 KB / 12.3 us, 263 B | 533.9 us, 221.0 KB | 3.3 → 4.6 → 5.9 → 7.2 | 7.4 → 8.8 → 10.0 → 11.2 | 3610 a second, p99 15.0 ms, 0 failed / 39922 a second, p99 5.2 ms, 0 failed | 3607 a second, p99 17.3 ms, 0 failed |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 727.8 us, 246.3 KB / 13.3 us, 263 B | 530.9 us, 221.0 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.8 → 10.0 → 11.2 | 2423 a second, p99 68.5 ms, 0 failed / 37630 a second, p99 2.0 ms, 0 failed | 4482 a second, p99 3.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 722.8 us, 246.3 KB / 11.8 us, 263 B | 529.7 us, 221.0 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.8 → 10.0 → 11.2 | 3279 a second, p99 26.3 ms, 0 failed / 36250 a second, p99 10.4 ms, 0 failed | 4081 a second, p99 14.6 ms, 0 failed |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 720.4 us, 245.9 KB / 12.8 us, 263 B | 526.7 us, 220.4 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 2645 a second, p99 72.7 ms, 0 failed / 38612 a second, p99 2.1 ms, 0 failed | 4347 a second, p99 3.7 ms, 0 failed |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 721.9 us, 245.9 KB / 12.1 us, 263 B | 531.0 us, 220.4 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.8 → 10.0 → 11.2 | 2652 a second, p99 62.1 ms, 0 failed / 44885 a second, p99 1.8 ms, 0 failed | 4159 a second, p99 14.3 ms, 0 failed |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 716.5 us, 245.7 KB / 12.2 us, 263 B | 528.9 us, 220.6 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 2478 a second, p99 99.8 ms, 0 failed / 39216 a second, p99 1.9 ms, 0 failed | 4003 a second, p99 15.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 730.2 us, 245.7 KB / 11.7 us, 263 B | 532.0 us, 220.6 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 3491 a second, p99 16.4 ms, 0 failed / 39756 a second, p99 1.8 ms, 0 failed | 4368 a second, p99 9.7 ms, 0 failed |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 712.5 us, 245.7 KB / 11.9 us, 263 B | 533.2 us, 220.6 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 3635 a second, p99 8.4 ms, 0 failed / 35768 a second, p99 1.8 ms, 0 failed | 3536 a second, p99 17.9 ms, 0 failed |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 717.2 us, 245.7 KB / 11.5 us, 263 B | 525.1 us, 220.6 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 2977 a second, p99 9.2 ms, 0 failed / 29773 a second, p99 2.6 ms, 0 failed | 4389 a second, p99 3.4 ms, 0 failed |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 715.0 us, 245.5 KB / 11.9 us, 263 B | 530.1 us, 220.4 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 3409 a second, p99 31.0 ms, 0 failed / 31892 a second, p99 12.0 ms, 0 failed | 3245 a second, p99 25.8 ms, 0 failed |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 1.81 | 713.3 us, 245.8 KB / 11.9 us, 263 B | 526.2 us, 220.6 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 10.0 → 11.2 | 3023 a second, p99 50.0 ms, 0 failed / 38168 a second, p99 1.9 ms, 0 failed | 4612 a second, p99 3.0 ms, 0 failed |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 1.92 | 713.3 us, 246.3 KB / 11.6 us, 263 B | 533.9 us, 219.9 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.3 → 8.7 → 9.9 → 11.2 | 3609 a second, p99 16.9 ms, 0 failed / 35712 a second, p99 5.6 ms, 0 failed | 3554 a second, p99 18.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 1.88 | 715.1 us, 246.6 KB / 12.2 us, 263 B | 531.7 us, 220.1 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.4 → 8.7 → 9.9 → 11.2 | 2247 a second, p99 53.9 ms, 0 failed / 37174 a second, p99 10.5 ms, 0 failed | 4074 a second, p99 14.4 ms, 0 failed |
| 2026-12-30 | db-stage1 | 461bb9aae (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v17) | 2.88 | 713.5 us, 247.3 KB / 11.8 us, 263 B | 525.3 us, 220.5 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 2568 a second, p99 77.9 ms, 0 failed / 43721 a second, p99 1.9 ms, 0 failed | 4426 a second, p99 3.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | cee4f4780 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v16) | 2.45 | 719.9 us, 247.8 KB / 12.1 us, 263 B | 532.9 us, 220.5 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.3 → 8.7 → 9.9 → 11.2 | 3496 a second, p99 14.8 ms, 0 failed / 38418 a second, p99 4.2 ms, 0 failed | 3731 a second, p99 16.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 1.90 | 711.5 us, 247.2 KB / 12.5 us, 263 B | 527.2 us, 220.5 KB | 3.3 → 4.6 → 5.9 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 2507 a second, p99 56.1 ms, 0 failed / 39139 a second, p99 1.8 ms, 0 failed | 3789 a second, p99 15.6 ms, 0 failed |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.21 | 703.6 us, 246.3 KB / 12.0 us, 263 B | 525.0 us, 218.0 KB | 3.2 → 4.5 → 5.8 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 2393 a second, p99 63.8 ms, 0 failed / 39794 a second, p99 1.8 ms, 0 failed | 4352 a second, p99 3.6 ms, 0 failed |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.26 | 706.8 us, 246.2 KB / 13.0 us, 263 B | 529.8 us, 220.4 KB | 3.2 → 4.5 → 5.8 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 3648 a second, p99 14.5 ms, 0 failed / 40091 a second, p99 1.8 ms, 0 failed | 4427 a second, p99 3.9 ms, 0 failed |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.23 | 701.2 us, 246.3 KB / 11.8 us, 263 B | 527.9 us, 218.0 KB | 3.2 → 4.6 → 5.8 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 3596 a second, p99 18.3 ms, 0 failed / 39872 a second, p99 2.2 ms, 0 failed | 4060 a second, p99 15.6 ms, 0 failed |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.96 | 697.9 us, 246.3 KB / 11.9 us, 263 B | 523.8 us, 218.0 KB | 3.2 → 4.6 → 5.8 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 3710 a second, p99 15.8 ms, 0 failed / 40033 a second, p99 1.8 ms, 0 failed | 4486 a second, p99 3.2 ms, 0 failed |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.93 | 703.4 us, 246.2 KB / 11.7 us, 263 B | 524.5 us, 220.4 KB | 3.2 → 4.5 → 5.8 → 7.1 | 7.3 → 8.6 → 9.9 → 11.1 | 3544 a second, p99 16.7 ms, 0 failed / 40161 a second, p99 1.8 ms, 0 failed | 4422 a second, p99 3.4 ms, 0 failed |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.86 | 701.6 us, 246.2 KB / 12.6 us, 263 B | 532.4 us, 220.4 KB | 3.2 → 4.5 → 5.8 → 7.1 | 7.3 → 8.7 → 9.9 → 11.1 | 3694 a second, p99 10.4 ms, 0 failed / 35811 a second, p99 1.9 ms, 0 failed | 3497 a second, p99 20.0 ms, 0 failed |

### An app's start

| Date | Branch | Commit | Load | Setup, first | Setup, after | No Setup, first | No Setup, after |
|---|---|---|---|---|---|---|---|
<!-- db starts -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 39.3 ms, 4.6 MB / 4.0 ms, 18.8 KB | 18.6 ms, 3.1 MB / 171.7 us, 1.8 KB | 20.6 ms, 2.6 MB | 18.2 ms, 3.3 MB |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 37.6 ms, 4.6 MB / 4.0 ms, 18.8 KB | 19.3 ms, 3.1 MB / 173.4 us, 1.8 KB | 20.8 ms, 2.6 MB | 18.4 ms, 2.8 MB |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 42.4 ms, 4.6 MB / 4.0 ms, 18.8 KB | 17.0 ms, 3.0 MB / 171.5 us, 1.8 KB | 20.4 ms, 3.6 MB | 17.1 ms, 2.7 MB |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 37.6 ms, 3.6 MB / 3.9 ms, 18.8 KB | 19.4 ms, 3.2 MB / 175.3 us, 1.8 KB | 21.4 ms, 3.1 MB | 14.0 ms, 2.6 MB |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 37.4 ms, 3.5 MB / 4.1 ms, 18.8 KB | 17.8 ms, 4.1 MB / 172.8 us, 1.8 KB | 20.4 ms, 2.6 MB | 16.7 ms, 3.6 MB |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 38.7 ms, 4.9 MB / 3.9 ms, 18.8 KB | 18.5 ms, 3.2 MB / 173.6 us, 1.8 KB | 22.8 ms, 3.6 MB | 17.2 ms, 3.9 MB |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 41.2 ms, 5.0 MB / 4.1 ms, 18.8 KB | 16.9 ms, 4.2 MB / 172.6 us, 1.8 KB | 22.0 ms, 3.3 MB | 16.4 ms, 3.0 MB |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 39.3 ms, 4.6 MB / 3.9 ms, 18.8 KB | 18.2 ms, 4.2 MB / 174.6 us, 1.8 KB | 21.8 ms, 3.0 MB | 16.9 ms, 3.1 MB |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 40.1 ms, 4.2 MB / 4.0 ms, 18.8 KB | 16.4 ms, 3.3 MB / 174.2 us, 1.8 KB | 23.0 ms, 4.1 MB | 15.3 ms, 4.1 MB |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 40.2 ms, 5.2 MB / 4.1 ms, 18.8 KB | 16.8 ms, 4.2 MB / 173.4 us, 1.8 KB | 22.8 ms, 3.9 MB | 15.0 ms, 3.8 MB |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 41.9 ms, 5.0 MB / 3.9 ms, 18.8 KB | 19.6 ms, 3.5 MB / 173.3 us, 1.8 KB | 23.9 ms, 3.5 MB | 16.7 ms, 4.1 MB |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 39.8 ms, 4.6 MB / 4.0 ms, 18.8 KB | 16.6 ms, 3.3 MB / 173.1 us, 1.8 KB | 20.9 ms, 3.8 MB | 16.1 ms, 4.1 MB |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 39.6 ms, 4.9 MB / 4.2 ms, 18.8 KB | 20.2 ms, 4.2 MB / 169.9 us, 1.8 KB | 22.1 ms, 3.7 MB | 15.7 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 43.5 ms, 4.9 MB / 4.0 ms, 18.8 KB | 20.1 ms, 4.2 MB / 174.9 us, 1.8 KB | 21.0 ms, 3.0 MB | 16.9 ms, 3.1 MB |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 41.0 ms, 4.6 MB / 3.9 ms, 18.8 KB | 19.7 ms, 4.4 MB / 171.6 us, 1.8 KB | 21.3 ms, 3.0 MB | 16.6 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 40.9 ms, 5.0 MB / 4.0 ms, 18.8 KB | 20.4 ms, 4.2 MB / 173.8 us, 1.8 KB | 21.5 ms, 3.8 MB | 16.5 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 42.8 ms, 4.3 MB / 4.0 ms, 18.8 KB | 17.4 ms, 4.2 MB / 173.0 us, 1.8 KB | 21.1 ms, 2.9 MB | 15.8 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 1.81 | 39.5 ms, 4.2 MB / 4.2 ms, 18.8 KB | 17.5 ms, 3.4 MB / 172.4 us, 1.8 KB | 21.8 ms, 3.4 MB | 15.3 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 1.92 | 38.1 ms, 5.0 MB / 4.0 ms, 18.8 KB | 16.6 ms, 4.1 MB / 173.6 us, 1.8 KB | 21.9 ms, 3.8 MB | 15.8 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 1.88 | 39.1 ms, 5.0 MB / 3.9 ms, 18.8 KB | 16.2 ms, 4.1 MB / 173.7 us, 1.8 KB | 22.5 ms, 3.1 MB | 16.7 ms, 3.0 MB |
| 2026-12-30 | db-stage1 | 461bb9aae (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v17) | 2.88 | 36.8 ms, 4.8 MB / 4.0 ms, 18.8 KB | 17.8 ms, 4.3 MB / 173.6 us, 1.8 KB | 20.1 ms, 2.8 MB | 16.6 ms, 3.0 MB |
| 2026-12-30 | db-stage1 | cee4f4780 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v16) | 2.45 | 37.6 ms, 3.8 MB / 4.1 ms, 18.8 KB | 15.3 ms, 3.2 MB / 177.1 us, 1.8 KB | 22.7 ms, 3.1 MB | 15.7 ms, 4.0 MB |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 1.90 | 41.1 ms, 5.0 MB / 4.0 ms, 18.8 KB | 18.1 ms, 4.1 MB / 173.5 us, 1.8 KB | 21.7 ms, 3.7 MB | 17.5 ms, 3.1 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.21 | 37.9 ms, 4.7 MB / 4.0 ms, 18.8 KB | 16.2 ms, 3.9 MB / 171.4 us, 1.8 KB | 23.1 ms, 3.3 MB | 16.3 ms, 3.9 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.26 | 38.2 ms, 4.7 MB / 4.2 ms, 18.8 KB | 16.1 ms, 3.2 MB / 171.6 us, 1.8 KB | 20.6 ms, 3.7 MB | 16.5 ms, 2.9 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.23 | 37.7 ms, 4.1 MB / 4.0 ms, 18.8 KB | 18.2 ms, 3.4 MB / 172.8 us, 1.8 KB | 20.5 ms, 3.7 MB | 15.1 ms, 2.9 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.96 | 39.9 ms, 4.6 MB / 3.9 ms, 18.8 KB | 18.7 ms, 4.1 MB / 170.0 us, 1.8 KB | 22.2 ms, 2.9 MB | 14.7 ms, 3.9 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.93 | 36.8 ms, 4.7 MB / 4.0 ms, 18.8 KB | 16.5 ms, 3.2 MB / 172.4 us, 1.8 KB | 21.5 ms, 3.7 MB | 16.9 ms, 2.9 MB |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.86 | 36.4 ms, 4.7 MB / 4.0 ms, 18.8 KB | 19.2 ms, 4.3 MB / 174.2 us, 1.8 KB | 21.3 ms, 3.3 MB | 16.6 ms, 2.9 MB |

### A table, no SQLite

| Date | Branch | Commit | Load | csv, 20,000 rows | `where` on it | sort | The part's seconds |
|---|---|---|---|---|---|---|---|
<!-- db table -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 6.5 ms, 4.3 MB | 18.8 ms, 18.7 MB | 53.0 ms, 18.6 MB | 52 |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 6.3 ms, 4.3 MB | 18.0 ms, 18.7 MB | 53.0 ms, 18.6 MB | 52 |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 4.9 ms, 4.3 MB | 17.7 ms, 18.7 MB | 53.1 ms, 18.6 MB | 52 |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 5.2 ms, 4.3 MB | 19.4 ms, 18.7 MB | 55.8 ms, 18.6 MB | 53 |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 5.0 ms, 4.3 MB | 20.5 ms, 18.6 MB | 53.0 ms, 18.4 MB | 52 |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 11.8 ms, 4.3 MB | 20.2 ms, 18.7 MB | 54.8 ms, 18.6 MB | 53 |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 10.1 ms, 4.3 MB | 19.6 ms, 20.2 MB | 54.1 ms, 20.1 MB | 53 |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 6.6 ms, 4.3 MB | 18.7 ms, 20.2 MB | 53.1 ms, 20.1 MB | 52 |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 12.3 ms, 4.3 MB | 18.8 ms, 20.2 MB | 53.7 ms, 20.1 MB | 53 |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 4.9 ms, 4.3 MB | 18.5 ms, 20.2 MB | 52.1 ms, 20.1 MB | 52 |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 4.9 ms, 4.3 MB | 19.6 ms, 20.2 MB | 55.4 ms, 20.1 MB | 53 |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 4.5 ms, 4.3 MB | 19.5 ms, 20.2 MB | 54.8 ms, 20.1 MB | 53 |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 5.2 ms, 4.3 MB | 19.1 ms, 20.2 MB | 53.1 ms, 20.1 MB | 53 |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 4.4 ms, 4.3 MB | 19.0 ms, 20.2 MB | 53.8 ms, 20.1 MB | 52 |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 10.9 ms, 4.3 MB | 19.2 ms, 20.2 MB | 53.0 ms, 20.1 MB | 52 |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 5.3 ms, 4.3 MB | 18.5 ms, 20.2 MB | 52.5 ms, 20.1 MB | 52 |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 5.0 ms, 4.3 MB | 18.5 ms, 20.2 MB | 53.4 ms, 20.1 MB | 53 |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 1.81 | 4.5 ms, 4.3 MB | 18.3 ms, 20.2 MB | 52.5 ms, 20.1 MB | 52 |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 1.92 | 6.5 ms, 4.3 MB | 20.6 ms, 20.2 MB | 53.1 ms, 20.1 MB | 45 |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 1.88 | 5.5 ms, 4.3 MB | 18.9 ms, 20.2 MB | 52.7 ms, 20.1 MB | 45 |
| 2026-12-30 | db-stage1 | 461bb9aae (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v17) | 2.88 | 4.4 ms, 4.3 MB | 19.6 ms, 20.2 MB | 54.9 ms, 20.1 MB | 45 |
| 2026-12-30 | db-stage1 | cee4f4780 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v16) | 2.45 | 5.0 ms, 4.3 MB | 19.2 ms, 20.2 MB | 53.0 ms, 20.1 MB | 46 |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 1.90 | 5.0 ms, 4.3 MB | 19.1 ms, 20.2 MB | 51.3 ms, 20.1 MB | 45 |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.21 | 5.1 ms, 4.3 MB | 18.7 ms, 20.2 MB | 53.1 ms, 20.1 MB | 40 |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.26 | 5.0 ms, 4.3 MB | 18.4 ms, 20.2 MB | 52.3 ms, 20.1 MB | 39 |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 1.23 | 6.2 ms, 4.3 MB | 19.7 ms, 20.2 MB | 54.7 ms, 20.1 MB | 39 |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.96 | 5.4 ms, 4.3 MB | 18.6 ms, 20.2 MB | 53.8 ms, 20.1 MB | 39 |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.93 | 6.3 ms, 4.3 MB | 19.8 ms, 20.2 MB | 53.4 ms, 20.1 MB | 39 |
| 2026-12-30 | db-stage1 | 2e22711a3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer db bench) | 0.86 | 5.9 ms, 4.3 MB | 18.5 ms, 20.2 MB | 51.3 ms, 20.1 MB | 39 |

### An update, and a list in one step

Each number is plang's / SQLite's alone. `Update` is one step; the lists are 10,000 rows in one step, one transaction.

| Date | Branch | Commit | Load | Update step | List of 10,000 | List into two foreign keys |
|---|---|---|---|---|---|---|
<!-- db lists -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 57.1 us, 22.4 KB / 2.3 us, 3 B | 74.2 ms, 40.4 MB / 8.0 ms, 616 B | 105.2 ms, 60.2 MB / 9.3 ms, 648 B |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 58.9 us, 22.4 KB / 2.3 us, 3 B | 77.3 ms, 40.4 MB / 7.2 ms, 616 B | 106.9 ms, 60.2 MB / 9.1 ms, 648 B |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 57.6 us, 22.4 KB / 2.3 us, 3 B | 74.1 ms, 40.4 MB / 7.1 ms, 616 B | 105.6 ms, 60.2 MB / 9.0 ms, 648 B |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 57.1 us, 22.4 KB / 2.3 us, 3 B | 76.7 ms, 40.4 MB / 8.0 ms, 616 B | 109.7 ms, 60.2 MB / 9.0 ms, 648 B |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 57.1 us, 22.4 KB / 2.2 us, 3 B | 78.9 ms, 40.4 MB / 8.3 ms, 616 B | 110.5 ms, 60.2 MB / 9.1 ms, 648 B |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 61.4 us, 22.4 KB / 2.2 us, 3 B | 77.7 ms, 40.4 MB / 7.0 ms, 616 B | 108.5 ms, 60.2 MB / 9.0 ms, 648 B |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 58.8 us, 23.6 KB / 2.3 us, 3 B | 75.9 ms, 42.1 MB / 7.8 ms, 616 B | 107.7 ms, 61.9 MB / 8.9 ms, 648 B |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 57.0 us, 23.6 KB / 2.3 us, 3 B | 78.7 ms, 42.1 MB / 8.1 ms, 616 B | 108.0 ms, 61.9 MB / 10.1 ms, 648 B |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 58.4 us, 23.6 KB / 2.3 us, 3 B | 76.2 ms, 42.1 MB / 8.2 ms, 616 B | 106.4 ms, 61.9 MB / 10.0 ms, 648 B |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 58.5 us, 23.6 KB / 2.4 us, 3 B | 75.6 ms, 42.1 MB / 7.3 ms, 616 B | 104.4 ms, 61.9 MB / 9.4 ms, 648 B |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 58.8 us, 23.8 KB / 2.3 us, 3 B | 76.2 ms, 42.1 MB / 7.3 ms, 616 B | 107.7 ms, 61.9 MB / 9.0 ms, 648 B |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 56.9 us, 23.8 KB / 2.4 us, 3 B | 76.7 ms, 42.1 MB / 8.1 ms, 616 B | 106.4 ms, 61.9 MB / 9.9 ms, 648 B |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 56.1 us, 23.6 KB / 2.3 us, 3 B | 77.3 ms, 42.1 MB / 7.8 ms, 616 B | 108.9 ms, 61.9 MB / 9.2 ms, 648 B |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 54.2 us, 23.6 KB / 2.3 us, 3 B | 77.2 ms, 42.1 MB / 8.1 ms, 616 B | 108.0 ms, 61.9 MB / 9.3 ms, 648 B |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 54.4 us, 23.6 KB / 2.3 us, 3 B | 75.2 ms, 42.1 MB / 7.6 ms, 616 B | 105.8 ms, 61.9 MB / 9.1 ms, 648 B |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 53.7 us, 23.6 KB / 2.3 us, 3 B | 74.7 ms, 42.1 MB / 8.0 ms, 616 B | 104.8 ms, 61.9 MB / 8.9 ms, 648 B |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 53.3 us, 23.6 KB / 2.4 us, 3 B | 74.3 ms, 42.1 MB / 8.3 ms, 616 B | 105.4 ms, 61.9 MB / 10.1 ms, 648 B |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 1.81 | 53.7 us, 23.7 KB / 2.3 us, 3 B | 79.6 ms, 42.1 MB / 7.9 ms, 616 B | 110.5 ms, 61.9 MB / 9.1 ms, 648 B |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 1.92 | 52.5 us, 23.7 KB / 2.3 us, 3 B | 75.9 ms, 42.1 MB / 7.5 ms, 616 B | 104.3 ms, 61.9 MB / 9.6 ms, 648 B |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 1.88 | 53.1 us, 23.7 KB / 2.3 us, 3 B | 75.8 ms, 42.1 MB / 7.1 ms, 616 B | 106.9 ms, 61.9 MB / 9.1 ms, 648 B |
| 2026-12-30 | db-stage1 | 461bb9aae (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v17) | 2.88 | 53.0 us, 23.9 KB / 2.4 us, 3 B | 75.0 ms, 42.1 MB / 7.8 ms, 616 B | 107.2 ms, 61.9 MB / 8.9 ms, 648 B |
| 2026-12-30 | db-stage1 | cee4f4780 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v16) | 2.45 | 53.6 us, 23.9 KB / 2.3 us, 3 B | 89.9 ms, 52.0 MB / 7.8 ms, 616 B | 120.9 ms, 71.8 MB / 9.1 ms, 648 B |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 1.90 | 53.3 us, 23.8 KB / 2.3 us, 3 B | 74.9 ms, 42.1 MB / 8.1 ms, 616 B | 104.9 ms, 61.9 MB / 9.9 ms, 648 B |

## Rows, a database for each user (from run 7)

The part `source` of `mode/db` (`BENCH_DB=source` runs it alone). Insert and select one: on a `users/5` that is
open, said in the step / set above it / the program's own beside them. Deep: a step ten goals down / the same step alone.

| Date | Branch | Commit | Load | Insert | Select one | Deep | First read, new user | First write, new user | One open holds | A step on one that was closed |
|---|---|---|---|---|---|---|---|---|---|---|
<!-- db sources -->
| 2026-12-31 | db-stage1 | dedf2d91dd (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v43) | 2.99 | 56.9 us, 15.6 KB / 53.2 us, 14.4 KB / 51.5 us, 14.2 KB | 33.6 us, 11.2 KB / 30.0 us, 9.9 KB / 28.6 us, 9.7 KB | 29.8 us, 10.3 KB / 28.4 us, 9.7 KB | 1.4 ms, 240.7 KB | 4.8 ms, 403.8 KB | 17.6 KB / 192.4 KB / 4.0 files | 138.8 us, 33.0 KB |
| 2026-12-31 | db-stage1 | a5b5755430 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v40) | 2.76 | 57.2 us, 15.6 KB / 53.1 us, 14.4 KB / 51.5 us, 14.2 KB | 34.7 us, 11.2 KB / 30.8 us, 9.9 KB / 28.9 us, 9.7 KB | 30.7 us, 10.3 KB / 29.4 us, 9.7 KB | 1.4 ms, 240.7 KB | 4.8 ms, 403.8 KB | 17.6 KB / 192.4 KB / 4.0 files | 131.5 us, 33.0 KB |
| 2026-12-31 | db-stage1 | 80730ae0da (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v39) | 2.95 | 56.2 us, 15.6 KB / 51.7 us, 14.4 KB / 53.9 us, 14.2 KB | 34.1 us, 11.2 KB / 30.1 us, 9.9 KB / 28.5 us, 9.7 KB | 30.2 us, 10.3 KB / 28.4 us, 9.7 KB | 1.4 ms, 240.7 KB | 4.9 ms, 403.8 KB | 17.6 KB / 192.4 KB / 4.0 files | 130.0 us, 33.0 KB |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 B again) | 2.47 | 55.4 us, 15.6 KB / 51.8 us, 14.4 KB / 50.5 us, 14.2 KB | 34.2 us, 11.2 KB / 29.4 us, 9.9 KB / 28.0 us, 9.7 KB | 29.3 us, 10.3 KB / 28.1 us, 9.7 KB | 1.4 ms, 241.7 KB | 4.8 ms, 406.1 KB | 18.1 KB / 192.4 KB / 4.0 files | 131.1 us, 33.0 KB |
| 2026-12-31 |  | 8cb852d8aa (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38 A: before events) | 2.41 | 56.1 us, 15.6 KB / 52.9 us, 14.4 KB / 50.3 us, 14.1 KB | 33.5 us, 11.2 KB / 29.6 us, 9.9 KB / 28.1 us, 9.7 KB | 29.7 us, 10.3 KB / 28.3 us, 9.7 KB | 1.3 ms, 239.4 KB | 4.9 ms, 402.5 KB | 16.8 KB / 192.4 KB / 4.0 files | 131.2 us, 33.0 KB |
| 2026-12-31 | db-stage1 | 9413053d70 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v38) | 2.36 | 55.6 us, 15.6 KB / 52.5 us, 14.4 KB / 55.1 us, 14.2 KB | 33.5 us, 11.2 KB / 29.9 us, 9.9 KB / 27.8 us, 9.7 KB | 29.8 us, 10.3 KB / 28.1 us, 9.7 KB | 1.4 ms, 241.7 KB | 4.9 ms, 406.1 KB | 18.1 KB / 192.4 KB / 4.0 files | 130.9 us, 33.0 KB |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 1.75 | 63.2 us, 16.4 KB / 53.3 us, 15.2 KB / 51.9 us, 15.0 KB | 33.8 us, 11.6 KB / 29.5 us, 10.4 KB / 27.8 us, 10.1 KB | 29.2 us, 10.7 KB / 27.8 us, 10.1 KB | 1.4 ms, 257.9 KB | 5.0 ms, 423.1 KB | 16.3 KB / 192.4 KB / 4.0 files | 131.6 us, 33.9 KB |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30 again) | 1.57 | 55.7 us, 16.4 KB / 52.2 us, 15.2 KB / 54.2 us, 15.0 KB | 32.4 us, 11.5 KB / 29.4 us, 10.4 KB / 27.7 us, 10.1 KB | 29.3 us, 10.7 KB / 27.8 us, 10.1 KB | 1.4 ms, 256.4 KB | 5.4 ms, 420.4 KB | 16.3 KB / 192.4 KB / 4.0 files | 130.2 us, 33.8 KB |
| 2026-12-30 | db-stage1 | f8c329c57 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v30) | 2.79 | 59.1 us, 16.4 KB / 59.2 us, 15.2 KB / 51.6 us, 15.0 KB | 33.0 us, 11.5 KB / 29.7 us, 10.4 KB / 27.7 us, 10.1 KB | 29.8 us, 10.7 KB / 27.8 us, 10.1 KB | 1.4 ms, 256.4 KB | 4.9 ms, 420.4 KB | 16.2 KB / 192.4 KB / 4.0 files | 136.6 us, 33.8 KB |
| 2026-12-30 | db-stage1 | 229bd88c0 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v29) | 1.47 | 63.1 us, 16.4 KB / 53.1 us, 15.2 KB / 51.5 us, 15.0 KB | 33.3 us, 11.5 KB / 29.7 us, 10.4 KB / 28.2 us, 10.1 KB | 29.8 us, 10.7 KB / 28.1 us, 10.1 KB | 1.4 ms, 256.4 KB | 5.2 ms, 420.3 KB | 16.2 KB / 192.4 KB / 4.0 files | 131.2 us, 33.8 KB |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.30 | 56.7 us, 16.6 KB / 53.9 us, 15.4 KB / 55.8 us, 15.2 KB | 34.1 us, 11.7 KB / 30.0 us, 10.5 KB / 28.5 us, 10.3 KB | 30.2 us, 10.9 KB / 28.6 us, 10.3 KB | 1.4 ms, 260.3 KB | 5.1 ms, 449.8 KB | 16.1 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.3 KB |
| 2026-12-30 | db-stage1 | 761d3a40c (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.16 | 57.7 us, 16.6 KB / 53.0 us, 15.4 KB / 56.3 us, 15.2 KB | 33.3 us, 11.7 KB / 29.7 us, 10.5 KB / 28.3 us, 10.3 KB | 29.9 us, 10.9 KB / 28.4 us, 10.3 KB | 1.4 ms, 261.8 KB | 5.1 ms, 449.8 KB | 16.0 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.3 KB |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 1.69 | 53.8 us, 16.4 KB / 48.8 us, 15.2 KB / 48.1 us, 15.0 KB | 32.7 us, 11.5 KB / 29.2 us, 10.4 KB / 27.4 us, 10.1 KB | 29.1 us, 10.7 KB / 27.5 us, 10.1 KB | 1.4 ms, 252.6 KB | 5.1 ms, 445.7 KB | 16.1 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.0 KB |
| 2026-12-30 | db-stage1 | 24be478b6 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.75 | 58.9 us, 16.4 KB / 49.4 us, 15.2 KB / 54.2 us, 15.0 KB | 33.5 us, 11.5 KB / 29.9 us, 10.4 KB / 28.6 us, 10.1 KB | 30.0 us, 10.7 KB / 28.9 us, 10.1 KB | 1.4 ms, 254.8 KB | 5.0 ms, 445.7 KB | 16.1 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.0 KB |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22 again) | 1.47 | 54.2 us, 16.4 KB / 48.9 us, 15.2 KB / 47.2 us, 15.0 KB | 33.4 us, 11.5 KB / 30.2 us, 10.4 KB / 28.5 us, 10.1 KB | 29.7 us, 10.7 KB / 28.1 us, 10.1 KB | 1.4 ms, 252.8 KB | 5.0 ms, 445.7 KB | 16.0 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.0 KB |
| 2026-12-30 | db-stage1 | 4e8c00e37 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v22) | 2.52 | 57.0 us, 16.4 KB / 49.2 us, 15.2 KB / 47.5 us, 15.0 KB | 32.8 us, 11.5 KB / 29.4 us, 10.4 KB / 28.1 us, 10.1 KB | 29.6 us, 10.7 KB / 28.0 us, 10.1 KB | 1.4 ms, 252.7 KB | 5.1 ms, 445.7 KB | 16.1 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.0 KB |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 1.59 | 53.8 us, 16.5 KB / 54.0 us, 15.2 KB / 46.8 us, 15.0 KB | 33.6 us, 11.6 KB / 29.6 us, 10.4 KB / 28.3 us, 10.1 KB | 29.8 us, 10.7 KB / 28.2 us, 10.1 KB | 1.4 ms, 253.0 KB | 5.2 ms, 444.5 KB | 16.1 KB / 177.0 KB / 3.0 files | 2.6 ms, 180.1 KB |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 0.79 | 67.9 us, 20.2 KB / 50.2 us, 15.4 KB / 48.2 us, 15.1 KB | 44.0 us, 15.3 KB / 30.7 us, 10.4 KB / 28.7 us, 10.2 KB | 30.3 us, 10.8 KB / 28.6 us, 10.2 KB | 1.7 ms, 255.8 KB | 5.4 ms, 444.4 KB | 16.3 KB + 177.0 KB, 3 files | 2.6 ms, 179.4 KB |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 0.66 | 69.1 us, 20.2 KB / 53.2 us, 15.4 KB / 47.9 us, 15.1 KB | 43.6 us, 15.3 KB / 30.4 us, 10.4 KB / 28.2 us, 10.2 KB | 30.0 us, 10.8 KB / 29.2 us, 10.2 KB | 1.6 ms, 253.6 KB | 5.4 ms, 458.0 KB | 16.1 KB + 177.0 KB, 3 files | 2.6 ms, 179.4 KB |

## Rows, db in memory (until run 4; the part is no longer run)

Each number is plang's / SQLite's alone, in one process, a database in memory (`mode/db`). An insert and a select of one
row take a connection and give it back; the loop is 10,000 inserts on one. The rows are 100,000 of five columns. The last
two have no SQLite in them.

The three said in **a step** (from run 4 on) are the insert and the select in a goal of a hundred such steps, each step's
share of it, and one step that goes over a list of 10,000. **First of the rows** is of a select of two rows from run 4 on:
a select's rows are read to their end before the next one in its run, which over 100,000 rows would be the number. A row
before it is compared by its bytes only with that in mind.

| Date | Branch | Commit | Load | Insert | One by id | 10,000 inserts | First of the rows | All the rows | What they weigh | csv, 20,000 rows | `where` on it | Each row once more | csv sorted | Insert, a step | One by id, a step | 10,000 inserts, a step |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-12-30 | db-stage1 | 18bffa671 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v11) | 1.79 | 4.1 us, 1.4 KB / 2.1 us, 64 B | 4.7 us, 2.1 KB / 1.2 us, 264 B | 39.9 ms, 13.2 MB / 20.8 ms, 625.3 KB | 4.0 us, 2.1 KB / 1.0 us, 256 B | 104.4 ms, 22.6 MB / 91.8 ms, 27.2 MB | 20.6 MB / 26.2 MB | 5.1 ms, 4.3 MB | 18.7 ms, 20.2 MB | 90.7 ms, 147.2 MB | 52.7 ms, 20.1 MB | 75.1 us, 41.0 KB | 36.4 us, 15.9 KB | 800.9 ms, 421.5 MB |
| 2026-12-30 | db-stage1 | 7c3882a32+dirty (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 4 round 3) | 1.80 | 4.1 us, 1.4 KB / 2.2 us, 64 B | 4.6 us, 2.1 KB / 1.2 us, 264 B | 39.4 ms, 13.2 MB / 22.1 ms, 625.3 KB | 3.8 us, 2.1 KB / 1.1 us, 256 B | 110.4 ms, 22.6 MB / 95.2 ms, 27.2 MB | 20.6 MB / 26.2 MB | 5.4 ms, 4.3 MB | 18.0 ms, 20.2 MB | 89.0 ms, 147.2 MB | 51.6 ms, 20.1 MB | 74.4 us, 41.0 KB | 36.0 us, 15.9 KB | 789.1 ms, 422.1 MB |
| 2026-12-30 | db-stage1 | 7136c74bf (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v10) | 1.83 | 4.0 us, 1.4 KB / 2.2 us, 64 B | 4.5 us, 2.1 KB / 1.2 us, 264 B | 38.6 ms, 13.2 MB / 21.5 ms, 625.3 KB | 3.8 us, 2.1 KB / 1.1 us, 256 B | 104.6 ms, 22.6 MB / 94.2 ms, 27.2 MB | 20.6 MB / 26.2 MB | 7.8 ms, 4.3 MB | 18.1 ms, 20.2 MB | 85.7 ms, 147.2 MB | 53.2 ms, 20.1 MB | 73.1 us, 41.0 KB | 35.6 us, 15.9 KB | 785.9 ms, 422.1 MB |
| 2026-12-30 | db-stage1 | 53f29d877+dirty (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 4 round 2) | 1.64 | 4.1 us, 1.4 KB / 2.2 us, 64 B | 4.4 us, 2.1 KB / 1.1 us, 264 B | 39.0 ms, 13.2 MB / 21.2 ms, 625.3 KB | 3.8 us, 2.1 KB / 1.1 us, 256 B | 108.4 ms, 22.6 MB / 97.3 ms, 27.2 MB | 20.6 MB / 26.2 MB | 5.7 ms, 4.3 MB | 17.8 ms, 20.2 MB | 86.7 ms, 147.2 MB | 52.1 ms, 20.1 MB | 75.1 us, 41.0 KB | 36.8 us, 15.9 KB | 804.5 ms, 422.1 MB |
| 2026-12-30 | db-stage1 | 8c17e2045 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 4) | 1.67 | 4.1 us, 1.4 KB / 2.1 us, 64 B | 4.6 us, 2.1 KB / 1.2 us, 264 B | 39.9 ms, 13.2 MB / 21.5 ms, 625.3 KB | 3.9 us, 2.1 KB / 1.1 us, 256 B | 100.6 ms, 22.6 MB / 90.2 ms, 27.2 MB | 20.6 MB / 26.2 MB | 5.9 ms, 4.3 MB | 19.0 ms, 20.2 MB | 88.7 ms, 147.2 MB | 52.5 ms, 20.1 MB | 86.2 us, 43.8 KB | 47.4 us, 18.7 KB | 914.4 ms, 449.5 MB |
| 2026-12-30 | db-stage1 | ebf9e5497 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v9) | 1.85 | 3.7 us, 1.2 KB / 2.2 us, 64 B | 4.0 us, 1.9 KB / 1.2 us, 264 B | 35.8 ms, 11.4 MB / 22.1 ms, 625.3 KB | 24.4 us, 6.0 KB / 1.1 us, 256 B | 104.7 ms, 22.6 MB / 91.6 ms, 27.2 MB | 20.6 MB / 26.2 MB | 8.3 ms, 4.3 MB | 18.8 ms, 20.2 MB | 83.7 ms, 147.2 MB | 52.2 ms, 20.1 MB |
| 2026-12-30 | db-stage1 | 465d0efcf (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 3) | 1.66 | 3.8 us, 1.2 KB / 2.2 us, 64 B | 4.4 us, 1.9 KB / 1.3 us, 264 B | 36.6 ms, 11.4 MB / 22.3 ms, 625.3 KB | 24.3 us, 6.0 KB / 1.0 us, 256 B | 105.5 ms, 22.6 MB / 93.6 ms, 27.2 MB | 20.6 MB / 26.2 MB | 6.1 ms, 4.3 MB | 19.4 ms, 20.2 MB | 87.5 ms, 147.2 MB | 54.4 ms, 20.1 MB |
| 2026-12-30 | db-stage1 | 75ab9b1e3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v7) | 1.87 | 3.6 us, 1.0 KB / 2.1 us, 64 B | 4.4 us, 1.7 KB / 1.2 us, 264 B | 35.4 ms, 9.8 MB / 21.2 ms, 625.3 KB | 25.2 us, 5.8 KB / 1.1 us, 256 B | 169.9 ms, 50.1 MB / 96.4 ms, 27.2 MB | 48.1 MB / 26.2 MB | 17.6 ms, 7.9 MB | 15.6 ms, 14.1 MB |
| 2026-12-30 | db-stage1 | 42b6bb0f9 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 2 after its review) | 2.47 | 3.6 us, 1.0 KB / 2.1 us, 64 B | 4.5 us, 1.7 KB / 1.1 us, 264 B | 35.1 ms, 9.8 MB / 20.4 ms, 625.3 KB | 25.5 us, 5.8 KB / 1.0 us, 256 B | 167.3 ms, 50.1 MB / 91.2 ms, 27.2 MB | 48.1 MB / 26.2 MB | 22.9 ms, 7.9 MB | 16.3 ms, 14.1 MB |
| 2026-12-30 | db-stage1 | db0804d65 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run2) | 1.75 | 3.7 us, 1.0 KB / 2.2 us, 64 B | 4.0 us, 1.7 KB / 1.2 us, 264 B | 36.0 ms, 9.8 MB / 21.6 ms, 625.3 KB | 25.6 us, 5.8 KB / 1.1 us, 256 B | 159.1 ms, 50.1 MB / 93.1 ms, 27.2 MB | 48.1 MB / 26.2 MB | 21.2 ms, 7.9 MB | 16.0 ms, 14.1 MB |
| 2026-12-30 | db-stage1 | cc5429cad (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 2) | 1.88 | 3.6 us, 1.0 KB / 2.2 us, 64 B | 4.0 us, 1.7 KB / 1.1 us, 264 B | 35.7 ms, 9.8 MB / 22.0 ms, 625.3 KB | 25.6 us, 5.8 KB / 1.0 us, 256 B | 155.6 ms, 50.1 MB / 94.1 ms, 27.2 MB | 48.1 MB / 26.2 MB | 20.7 ms, 7.9 MB | 16.3 ms, 14.1 MB |
| 2026-12-29 | db-stage1 | 9f70f37c4 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 1's code again with the longer warm-up: what run 2 is compared with) | 1.81 | 4.4 us, 1.0 KB / 2.1 us, 64 B | 4.7 us, 1.3 KB / 1.2 us, 264 B | 44.4 ms, 10.0 MB / 21.1 ms, 625.3 KB | 9.9 ms, 1.3 KB / 1.0 us, 256 B | 9.9 ms, 1.3 KB / 91.0 ms, 27.2 MB | - / 26.2 MB | 21.6 ms, 9.7 MB | 27.6 ms, 24.5 MB |
| 2026-12-29 | db-stage1 | 6e53fd5b3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 1's code: prepared each time, the rows stepped over and not given) | 2.61 | 7.6 us, 1.0 KB / 2.8 us, 64 B | 7.9 us, 1.3 KB / 1.8 us, 264 B | 54.1 ms, 10.0 MB / 23.9 ms, 625.3 KB | 13.9 ms, 1.3 KB / 1.4 us, 256 B | 13.9 ms, 1.3 KB / 105.4 ms, 27.2 MB | - / 26.2 MB | 22.5 ms, 9.7 MB | 32.9 ms, 24.5 MB |

## Rows

| Date | Branch | Commit | Load | Sub birth | Root birth | Sub request | Root request | Held, sub (MB) | Held, root (MB) | `plang --test` | C# sweep | Build, clean | Build, incr. |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
<!-- rows -->
| 2026-12-31 | runtime2 | c37cb067b (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v36 runtime2 A2) | 1.92 | 0.06 ms, 35 KB | 11.08 ms, 2121 KB | 0.68 ms, 175 KB | 14.89 ms, 3203 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-31 | runtime2 | c37cb067b (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v36 runtime2 A1) | 2.57 | 0.06 ms, 35 KB | 10.35 ms, 2112 KB | 0.68 ms, 173 KB | 15.13 ms, 3214 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-31 | db-stage1 | 749735540 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v36 B2) | 1.43 | 0.06 ms, 35 KB | 10.21 ms, 2231 KB | 0.65 ms, 170 KB | 15.90 ms, 3342 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-31 | db-stage1 | 749735540 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v36 B1) | 2.39 | 0.06 ms, 35 KB | 10.18 ms, 2230 KB | 0.65 ms, 172 KB | 16.07 ms, 3347 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-31 | db-stage1 | 6339f6f81 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v34) | 2.74 | 0.06 ms, 39 KB | 10.70 ms, 2310 KB | 0.69 ms, 210 KB | 16.40 ms, 3800 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.2 → 2.2 → 2.2 | - | - | - | - |
| 2026-12-30 | db-stage1 | 5879aade8 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v31) | 2.72 | 0.06 ms, 39 KB | 10.50 ms, 2295 KB | 0.67 ms, 210 KB | 16.38 ms, 3775 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.2 → 2.2 → 2.2 | - | - | - | - |
| 2026-12-30 | db-stage1 | 24be3a3cb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v21) | 2.37 | - | - | 0.70 ms, 209 KB | 16.04 ms, 3746 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.2 → 2.2 | - | - | - | - |
| 2026-12-30 | db-stage1 | fc918dceb (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v20) | 2.55 | - | - | 0.66 ms, 209 KB | 16.05 ms, 3744 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19 B2) | 2.53 | 0.06 ms, 39 KB | 10.36 ms, 2244 KB | 0.66 ms, 209 KB | 15.86 ms, 3733 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19 again) | 1.42 | 0.07 ms, 39 KB | 10.35 ms, 2252 KB | 0.66 ms, 209 KB | 15.91 ms, 3733 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 95f9c3f1a (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v19) | 3.10 | 0.08 ms, 39 KB | 12.28 ms, 2253 KB | 0.66 ms, 207 KB | 15.84 ms, 3732 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | e0e2dee14 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 6) | 2.76 | 0.07 ms, 39 KB | 10.04 ms, 2248 KB | 0.67 ms, 207 KB | 15.73 ms, 3722 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.2 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 4321eff3f (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run 5) | 2.95 | 0.07 ms, 39 KB | 10.23 ms, 2229 KB | 0.67 ms, 210 KB | 15.53 ms, 3689 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 18bffa671 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v11) | 2.74 | 0.07 ms, 39 KB | 10.02 ms, 2195 KB | 0.67 ms, 212 KB | 15.25 ms, 3666 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 7c3882a32+dirty (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 4 round 3) | 2.75 | 0.07 ms, 39 KB | 9.97 ms, 2198 KB | 0.68 ms, 210 KB | 15.30 ms, 3665 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 7136c74bf (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v10) | 2.65 | 0.07 ms, 39 KB | 10.30 ms, 2195 KB | 0.68 ms, 210 KB | 15.35 ms, 3665 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 53f29d877+dirty (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 4 round 2) | 2.40 | 0.07 ms, 39 KB | 10.00 ms, 2194 KB | 0.68 ms, 209 KB | 15.29 ms, 3660 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 8c17e2045 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 4) | 2.45 | 0.07 ms, 39 KB | 10.54 ms, 2194 KB | 0.67 ms, 212 KB | 15.37 ms, 3657 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | ebf9e5497 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v9) | 2.88 | 0.08 ms, 41 KB | 10.17 ms, 2149 KB | 0.67 ms, 209 KB | 15.35 ms, 3615 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 465d0efcf (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 3) | 2.42 | 0.07 ms, 41 KB | 9.64 ms, 2147 KB | 0.70 ms, 211 KB | 15.28 ms, 3611 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | 75ab9b1e3 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer v7) | 2.69 | 0.07 ms, 39 KB | 9.84 ms, 2160 KB | 0.67 ms, 215 KB | 15.26 ms, 3620 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | db0804d65 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, codeanalyzer run2) | 2.85 | 0.07 ms, 39 KB | 9.54 ms, 2165 KB | 0.67 ms, 211 KB | 15.22 ms, 3616 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-30 | db-stage1 | cc5429cad (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, run 2) | 2.77 | 0.07 ms, 39 KB | 9.55 ms, 2174 KB | 0.69 ms, 215 KB | 15.34 ms, 3625 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | db-stage1 | 440ef7a83 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus) | 2.89 | 0.07 ms, 39 KB | 9.45 ms, 2138 KB | 0.69 ms, 209 KB | 15.09 ms, 3590 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 4.3 s (529 pass, 0 fail) | 76.1 s (red: Modules) | 16.5 s | 6.7 s |
| 2026-12-30 | encryption-shape | 13d8322db (signature layers; codeanalyzer box, Intel Core i7-8665U; run 2, A B A B with 879035cbe) | 30.00 | 0.27 ms, 35 KB | 29.58 ms, 2112 KB | 1.54 ms, 172 KB | 59.30 ms, 3206 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption-shape | 13d8322db (signature layers; codeanalyzer box, Intel Core i7-8665U; run 1) | 30.00 | 0.28 ms, 35 KB | 31.13 ms, 2110 KB | 2.29 ms, 174 KB | 74.81 ms, 3206 KB | 1.5 → 2.1 → 2.1 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption-shape | 879035cbe (the parent; codeanalyzer box, Intel Core i7-8665U; run 2) | 30.00 | 0.28 ms, 35 KB | 27.00 ms, 2098 KB | 2.36 ms, 174 KB | 52.48 ms, 3185 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption-shape | 879035cbe (the parent; codeanalyzer box, Intel Core i7-8665U; run 1) | 30.00 | 0.31 ms, 35 KB | 40.43 ms, 2091 KB | 2.04 ms, 172 KB | 76.69 ms, 3190 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption | 5529c3a31 (stage 4 mended; codeanalyzer box, Intel Core i7-8665U; run 2) | 4.40 | 0.15 ms, 35 KB | 14.97 ms, 2088 KB | 1.23 ms, 174 KB | 25.78 ms, 3178 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption | 5529c3a31 (stage 4 mended; codeanalyzer box, Intel Core i7-8665U; run 1) | 10.44 | 0.21 ms, 35 KB | 18.80 ms, 2089 KB | 1.92 ms, 172 KB | 27.54 ms, 3181 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption | 2d906339b (stage 4; codeanalyzer box, Intel Core i7-8665U; root request +31 KB, 25 of it the nested setting's defaults) | 6.98 | 0.15 ms, 35 KB | 17.14 ms, 2083 KB | 1.30 ms, 174 KB | 27.02 ms, 3219 KB | - | - | - | - | - | - |
| 2026-12-30 | encryption | fbc307713 (before stage 4; codeanalyzer box, Intel Core i7-8665U) | 22.87 | 0.29 ms, 35 KB | 32.19 ms, 2086 KB | 1.94 ms, 171 KB | 30.99 ms, 3188 KB | - | - | - | - | - | - |
| 2026-12-30 | encryption | 5467f8611 (stage 3; codeanalyzer box, Intel Core i7-8665U; root's +35 KB over 22be2a055 is the class count: one empty class added there costs the same) | 19.06 | 0.23 ms, 35 KB | 24.20 ms, 2083 KB | 2.19 ms, 171 KB | 34.97 ms, 3189 KB | - | - | - | - | - | - |
| 2026-12-30 | encryption | 22be2a055 (before stage 3; codeanalyzer box, Intel Core i7-8665U; load high) | 91.83 | 0.36 ms, 35 KB | 54.08 ms, 2060 KB | 5.48 ms, 173 KB | 70.48 ms, 3158 KB | - | - | - | - | - | - |
| 2026-12-30 | encryption | def8d9d90 (enc-2a-fixes; codeanalyzer box, Intel Core i7-8665U; root request only, middle of 3 runs 3150, 3150, 3158; c7b68f615 again 3147, 3152, 3153; load high) | 27.00 | - | - | - | 25.31 ms, 3150 KB | - | - | - | - | - | - |
| 2026-12-30 | encryption | 119c4603b (enc-2a-head-bytes; codeanalyzer box, Intel Core i7-8665U; bytes only, load high) | 28.40 | 0.15 ms, 35 KB | 17.44 ms, 2058 KB | 1.86 ms, 172 KB | 31.59 ms, 3161 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption | c7b68f615 (enc-2a-parent-bytes; codeanalyzer box, Intel Core i7-8665U; bytes only) | 8.81 | 0.13 ms, 35 KB | 16.91 ms, 2067 KB | 1.85 ms, 171 KB | 26.95 ms, 3147 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption | 53d2a79ed (enc1-b; codeanalyzer box, Intel Core i7-8665U) | 2.01 | 0.14 ms, 35 KB | 16.57 ms, 2051 KB | 1.16 ms, 173 KB | 25.30 ms, 3150 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption | 53d2a79ed (enc1-a; codeanalyzer box, Intel Core i7-8665U) | 2.55 | 0.11 ms, 35 KB | 14.09 ms, 2048 KB | 1.04 ms, 173 KB | 24.01 ms, 3153 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption stage 0 | 0be5e5893 (enc1-stage0, for the parts, times at load 11; codeanalyzer box, Intel Core i7-8665U) | 11.02 | 0.19 ms, 35 KB | 21.61 ms, 2043 KB | 2.25 ms, 170 KB | 34.46 ms, 3135 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | encryption base | 06dd1c95d (enc1-b; codeanalyzer box, Intel Core i7-8665U) | 2.01 | 0.14 ms, 35 KB | 14.39 ms, 2023 KB | 1.02 ms, 168 KB | 26.39 ms, 3099 KB | 1.4 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 1.9 → 1.9 | - | - | - | - |
| 2026-12-30 | encryption base | 06dd1c95d (enc1-a; codeanalyzer box, Intel Core i7-8665U) | 2.78 | 0.11 ms, 35 KB | 13.52 ms, 2019 KB | 1.05 ms, 168 KB | 26.50 ms, 3101 KB | 1.4 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | - | - | - | - |
| 2026-12-30 | birth-cost | 6760dd8fb (codeanalyzer box, Intel Core i7-8665U, birth-cost) | 2.85 | 0.10 ms, 35 KB | 15.97 ms, 2018 KB | 1.21 ms, 173 KB | 26.94 ms, 3106 KB | 1.4 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 1.9 → 1.9 | - | - | - | - |
| 2026-12-30 | birth-cost base | 13682d2fa (codeanalyzer box, Intel Core i7-8665U, birth-cost base) | 2.46 | 0.13 ms, 37 KB | 16.87 ms, 2090 KB | 1.66 ms, 207 KB | 25.02 ms, 3427 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-30 | cleanup | 450fdc40c (codeanalyzer box, Intel Core i7-8665U, cleanup, load high) | 18.11 | 0.16 ms, 37 KB | 22.09 ms, 2085 KB | 1.24 ms, 203 KB | 47.36 ms, 3435 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-29 | no-reflection | 84c0d9a5d (review; codeanalyzer box, Intel Core i7-8665U) | 2.56 | 0.12 ms, 39 KB | 14.80 ms, 2090 KB | 1.71 ms, 209 KB | 31.24 ms, 3434 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-29 | equal-and-empty | d52dc4bf2 (codeanalyzer box, Intel Core i7-8665U @ 1.90GHz, 8 cpus, equal-and-empty review) | 2.07 | 0.16 ms, 39 KB | 14.44 ms, 2129 KB | 1.05 ms, 211 KB | 26.03 ms, 3576 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | equal-and-empty | d52dc4bf2 (codeanalyzer box, Intel Core i7-8665U @ 1.90GHz, 8 cpus, equal-and-empty review) | 2.72 | 0.22 ms, 39 KB | 14.79 ms, 2135 KB | 1.18 ms, 211 KB | 28.83 ms, 3574 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | equal-and-empty base | c8e643a0e (codeanalyzer box, Intel Core i7-8665U @ 1.90GHz, 8 cpus, equal-and-empty base) | 2.49 | 0.12 ms, 39 KB | 14.81 ms, 2196 KB | 1.06 ms, 208 KB | 27.18 ms, 3625 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | equal-and-empty base | c8e643a0e (codeanalyzer box, Intel Core i7-8665U @ 1.90GHz, 8 cpus, equal-and-empty base) | 2.98 | 0.20 ms, 39 KB | 15.29 ms, 2196 KB | 1.20 ms, 208 KB | 25.25 ms, 3633 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | option-read | 71ffec8a5 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, option-read part2) | 2.78 | 0.07 ms, 39 KB | 10.06 ms, 2186 KB | 0.66 ms, 208 KB | 15.48 ms, 3642 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | option-read | 3bc7b6274 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, option-read review) | 1.36 | 0.07 ms, 39 KB | 10.02 ms, 2187 KB | 0.66 ms, 210 KB | 15.35 ms, 3635 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | option-read | 3bc7b6274 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, option-read review) | 2.36 | 0.07 ms, 39 KB | 9.80 ms, 2192 KB | 0.66 ms, 210 KB | 15.57 ms, 3633 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | option-read base | d26355f4e (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, option-read review) | 1.68 | 0.07 ms, 39 KB | 9.97 ms, 2195 KB | 0.65 ms, 210 KB | 15.22 ms, 3645 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-29 | option-read base | d26355f4e (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, option-read review) | 2.52 | 0.07 ms, 39 KB | 10.38 ms, 2196 KB | 0.67 ms, 210 KB | 15.52 ms, 3636 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | kept-values | a69551c9b (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, kept-values-v2) | 2.49 | 0.07 ms, 39 KB | 9.90 ms, 2176 KB | 0.66 ms, 206 KB | 14.99 ms, 3588 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | kept-values | ac79da017 (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, kept-values) | 2.05 | 0.07 ms, 41 KB | 10.09 ms, 2177 KB | 0.71 ms, 206 KB | 15.22 ms, 3597 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | decider-model | ea027a1cc (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, decider-model-ptest) | 2.52 | - | - | - | - | - | - | 3.9 s (453 pass, 0 fail) | - | - | - |
| 2026-12-28 | decider-model | ea027a1cc (planghost, 11th Gen Intel(R) Core(TM) i5-11300H @ 3.10GHz, 8 cpus, decider-model) | 3.81 | - | - | - | - | - | - | - | 104.4 s (red: Modules) | - | - |
| 2026-12-28 | read-memory | 114f63daa (read-memory-review, on planghost: another machine, times not comparable) | 2.52 | - | - | 0.68 ms, 206 KB | 15.12 ms, 3590 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 |  | f3457b39d (allow-base) | 59.01 | - | - | 4.19 ms, 206 KB | 80.86 ms, 3597 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | allow-list | c8768c0d3 (allow-tip2) | 53.80 | - | - | 4.57 ms, 208 KB | 93.50 ms, 3610 KB | 1.6 → 2.1 → 2.2 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | allow-list | c8768c0d3 (allow-list) | 59.89 | - | - | 1.82 ms, 208 KB | 57.66 ms, 3608 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | runtime2 | 4aee30b31 (json-base-sweep) | 2.67 | - | - | - | - | - | - | - | 131.2 s (red: Modules) | - | - |
| 2026-12-28 | runtime2 | 4aee30b31 (json-base-ab2) | 2.28 | - | - | 1.09 ms, 206 KB | 27.57 ms, 3614 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | runtime2 | 4aee30b31 (json-base-ab1) | 2.99 | - | - | 1.02 ms, 208 KB | 30.22 ms, 3609 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | json-append | fae198bb3 (json-tip-sweep) | 2.82 | - | - | - | - | - | - | - | 133.6 s (red: Modules) | - | - |
| 2026-12-28 | json-append | fae198bb3 (json-append-sweep-again) | 1.67 | - | - | - | - | - | - | - | 145.2 s (red: Modules) | - | - |
| 2026-12-28 | json-append | fae198bb3 (json-tip-ab2) | 1.77 | - | - | 1.07 ms, 206 KB | 26.32 ms, 3585 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | json-append | fae198bb3 (json-tip-ab1) | 2.59 | - | - | 1.17 ms, 206 KB | 26.52 ms, 3588 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-28 | json-append | fae198bb3 (json-append) | 2.47 | 0.14 ms, 41 KB | 14.16 ms, 2153 KB | 1.05 ms, 208 KB | 27.94 ms, 3592 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 5.6 s (423 pass, 0 fail) | 206.9 s (red: Modules) | - | - |
| 2026-12-28 | last-answer | 67aaeae0b (build-again) | 2.58 | - | - | - | - | - | - | - | - | 36.0 s | 13.0 s |
| 2026-12-28 | last-answer | 67aaeae0b (tip) | 2.98 | 0.15 ms, 39 KB | 16.45 ms, 2183 KB | 1.15 ms, 206 KB | 25.67 ms, 3610 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 4.5 s (409 pass, 0 fail) | 111.4 s (red: Modules,Wire) | 68.3 s | 13.1 s |
| 2026-12-27 | permission-gate | 115db7de7 (cut3) | 3.08 | - | - | 1.05 ms, 206 KB | 23.89 ms, 3606 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | permission-gate | 115db7de7 (cut2) | 1.89 | 0.12 ms, 39 KB | 15.03 ms, 2178 KB | 1.03 ms, 206 KB | 27.11 ms, 3592 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | permission-gate | 115db7de7 (cut1) | 3.50 | 0.11 ms, 39 KB | 15.22 ms, 2172 KB | 1.03 ms, 206 KB | 23.51 ms, 3596 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | runtime2 | 3911f1222 (base-ab2) | 1.38 | 0.12 ms, 41 KB | 13.81 ms, 2134 KB | 0.96 ms, 209 KB | 22.11 ms, 3614 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | runtime2 | 3911f1222 (base-ab1) | 3.79 | 0.18 ms, 41 KB | 17.00 ms, 2129 KB | 1.23 ms, 211 KB | 22.36 ms, 3614 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | runtime2 | 3911f1222 (gate-base) | 3.70 | 0.12 ms, 41 KB | 13.05 ms, 2130 KB | 1.00 ms, 211 KB | 22.67 ms, 3613 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 4.1 s (381 pass, 0 fail) | - | - | - |
| 2026-12-27 | permission-gate | 4c026bf19 (at67) | 3.67 | 0.12 ms, 41 KB | 13.86 ms, 2165 KB | 1.01 ms, 211 KB | 23.66 ms, 3705 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | permission-gate | 1728577e8 (tip-ab2) | 1.29 | 0.12 ms, 41 KB | 14.13 ms, 2165 KB | 1.03 ms, 211 KB | 23.24 ms, 3721 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | permission-gate | 1728577e8 (tip-ab1) | 1.93 | 0.12 ms, 41 KB | 13.35 ms, 2177 KB | 1.03 ms, 213 KB | 22.93 ms, 3704 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-27 | permission-gate | 1728577e8 (gate-tip) | 3.74 | 0.15 ms, 41 KB | 18.76 ms, 2161 KB | 1.12 ms, 211 KB | 23.37 ms, 3714 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 4.2 s (393 pass, 0 fail) | - | - | - |
| 2026-12-27 | schema | 126a1111f (after-cuts) | 4.95 | - | - | - | - | - | - | - | 152.6 s (red: Modules) | - | - |
| 2026-12-27 | runtime2 | a9fe0e380 (again-base) | 7.61 | - | - | - | - | - | - | 3.9 s (338 pass, 0 fail) | - | 34.2 s | 12.7 s |
| 2026-12-27 | runtime2 | a9fe0e380 (end-base) | 7.74 | 0.16 ms, 53 KB | 13.38 ms, 2206 KB | 1.13 ms, 240 KB | 31.10 ms, 4038 KB | 1.6 → 2.2 → 2.2 → 2.2 → 2.0 | 0.1 → 2.1 → 2.1 → 2.1 → 1.1 | 4.3 s (338 pass, 0 fail) | 63.8 s (red: Modules) | 53.6 s | 10.5 s |
| 2026-12-27 | schema | 330361317 (again-plang) | 7.17 | - | - | - | - | - | - | 4.2 s (379 pass, 1 fail) | - | 49.9 s | 11.9 s |
| 2026-12-27 | schema | 330361317 (end-tip) | 7.28 | 0.11 ms, 41 KB | 14.72 ms, 2134 KB | 1.03 ms, 209 KB | 24.82 ms, 3613 KB | 1.5 → 2.1 → 2.1 → 2.1 → 2.0 | 0.1 → 2.1 → 2.1 → 2.1 → 1.1 | 4.9 s (379 pass, 1 fail) | 189.0 s (red: Modules) | 70.7 s | 17.2 s |
| 2026-12-27 | schema | 964838f7b (stage8) | 42.70 | 0.29 ms, 41 KB | 39.02 ms, 2128 KB | 3.56 ms, 211 KB | 66.40 ms, 3612 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 7.0 s (374 pass, 1 fail) | 298.3 s (red: Modules,Wire) | - | - |
| 2026-12-26 | schema | 316063c7a (stage7) | 33.17 | - | - | - | - | - | - | 5.3 s (377 pass, 1 fail) | 243.9 s (red: Modules) | - | - |
| 2026-12-26 | schema | e1eff7661 (stage5-again-2) | 1.90 | 0.15 ms, 41 KB | 16.80 ms, 2127 KB | 1.10 ms, 209 KB | 24.37 ms, 3606 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-26 |  | fab9cf265 (schema-start-2) | 1.88 | 0.17 ms, 53 KB | 14.23 ms, 2206 KB | 1.11 ms, 243 KB | 29.68 ms, 4045 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-26 | schema | e1eff7661 (stage5-again-1) | 1.56 | 0.15 ms, 41 KB | 15.65 ms, 2121 KB | 1.28 ms, 209 KB | 23.69 ms, 3612 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.0 → 2.0 | - | - | - | - |
| 2026-12-26 |  | fab9cf265 (schema-start-1) | 24.35 | 0.48 ms, 53 KB | 14.33 ms, 2204 KB | 1.10 ms, 241 KB | 27.38 ms, 4045 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-26 |  | 97dafa25d (before-167-2) | 2.17 | 0.26 ms, 53 KB | 19.51 ms, 2259 KB | 1.22 ms, 246 KB | 27.20 ms, 4082 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.2 → 2.2 → 2.2 | - | - | - | - |
| 2026-12-26 | schema | e1eff7661 (stage5-end-2) | 2.79 | 0.11 ms, 41 KB | 13.36 ms, 2128 KB | 0.96 ms, 209 KB | 24.27 ms, 3612 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.0 → 2.1 | - | - | - | - |
| 2026-12-26 |  | 97dafa25d (before-167-1) | 3.31 | 0.34 ms, 53 KB | 18.67 ms, 2256 KB | 1.18 ms, 244 KB | 30.65 ms, 4081 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.2 → 2.2 → 2.2 | - | - | - | - |
| 2026-12-26 | schema | e1eff7661 (stage5-end-1) | 2.73 | 0.16 ms, 41 KB | 14.98 ms, 2123 KB | 1.05 ms, 211 KB | 25.35 ms, 3612 KB | 1.5 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | 4.5 s (376 pass, 1 fail) | 138.7 s (red: Modules) | - | - |
| 2026-12-25 | schema | 2c6e70478 (ca-fix-plang-2) | 33.46 | 0.36 ms, 55 KB | 32.39 ms, 2244 KB | 2.03 ms, 245 KB | 51.14 ms, 4074 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-25 | schema | 2c6e70478 (ca-fix-plang-1) | 16.38 | 0.23 ms, 55 KB | 22.08 ms, 2242 KB | 2.35 ms, 243 KB | 32.91 ms, 4076 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-25 | schema | fab9cf265 (ca-schema-before-2) | 16.24 | 0.23 ms, 53 KB | 17.75 ms, 2202 KB | 1.35 ms, 243 KB | 51.69 ms, 4037 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-25 | schema | fab9cf265 (ca-schema-before-1) | 28.84 | 0.29 ms, 53 KB | 25.50 ms, 2225 KB | 2.61 ms, 241 KB | 61.11 ms, 4039 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-25 | schema | 49392dce4 (ca-schema-plang-2) | 24.08 | 0.25 ms, 53 KB | 21.85 ms, 2263 KB | 1.64 ms, 244 KB | 48.22 ms, 4081 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.2 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-25 | schema | 49392dce4 (ca-schema-plang-1) | 22.28 | 0.32 ms, 53 KB | 30.74 ms, 2264 KB | 2.35 ms, 246 KB | 49.41 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-25 | sensitive | cc27a4a07 (sensitive-head-2) | 2.98 | 0.17 ms, 55 KB | 13.81 ms, 2214 KB | 1.09 ms, 244 KB | 28.35 ms, 4043 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 4.5 s (338 pass, 0 fail) | 68.8 s (red: Modules) | - | - |
| 2026-12-25 | sensitive | cc27a4a07 (sensitive-head-1) | 2.68 | 0.19 ms, 55 KB | 16.30 ms, 2219 KB | 1.10 ms, 245 KB | 26.87 ms, 4043 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 4.1 s (338 pass, 0 fail) | 69.5 s (red: Modules) | - | - |
| 2026-12-25 | runtime2 | d200c5ae4 (runtime2-parent-2) | 2.99 | 0.21 ms, 53 KB | 14.48 ms, 2201 KB | 1.11 ms, 245 KB | 29.67 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 3.9 s (334 pass, 0 fail) | 65.9 s (red: Modules) | - | - |
| 2026-12-25 | runtime2 | d200c5ae4 (runtime2-parent-1) | 2.81 | 0.25 ms, 53 KB | 13.74 ms, 2201 KB | 1.07 ms, 243 KB | 26.85 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 4.0 s (334 pass, 0 fail) | 64.7 s (red: Modules) | - | - |
| 2026-12-25 | sensitive | f151d85f6 (sensitive-101) | 9.70 | - | - | - | - | - | - | 4.1 s (338 pass, 0 fail) | 70.2 s (red: Modules) | - | - |
| 2026-12-25 | sensitive | 1e6ebfe47 (sensitive-98) | 12.95 | - | - | - | - | - | - | 5.1 s (338 pass, 0 fail) | 84.4 s (red: Modules) | - | - |
| 2026-12-24 | sensitive | 171639b7a (sensitive-86) | 22.88 | 0.26 ms, 53 KB | 28.62 ms, 2204 KB | 2.59 ms, 243 KB | 50.09 ms, 4044 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 5.4 s (338 pass, 0 fail) | - | - | - |
| 2026-12-24 | sensitive | e7ec52ca4 (sensitive-80) | 11.94 | 0.32 ms, 53 KB | 19.59 ms, 2213 KB | 1.11 ms, 241 KB | 27.27 ms, 4032 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 4.1 s (338 pass, 0 fail) | - | - | - |
| 2026-12-24 | sensitive | a0b9a1f24 (sensitive-77) | 14.97 | 0.42 ms, 53 KB | 20.33 ms, 2206 KB | 1.40 ms, 245 KB | 34.52 ms, 4040 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 5.2 s (338 pass, 0 fail) | - | - | - |
| 2026-12-24 | sensitive | 7b961b59a (sensitive-66) | 18.28 | 0.36 ms, 53 KB | 28.10 ms, 2204 KB | 2.02 ms, 243 KB | 41.10 ms, 4036 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 4.2 s (338 pass, 0 fail) | - | - | - |
| 2026-12-24 | sensitive | 91d03e384 (sensitive-stage2) | 20.40 | 0.26 ms, 53 KB | 22.86 ms, 2206 KB | 2.62 ms, 243 KB | 45.95 ms, 4079 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 7.4 s (338 pass, 0 fail) | - | - | - |
| 2026-12-24 | sensitive | 666c23525 (sensitive-1b-round2) | 18.75 | 0.40 ms, 53 KB | 20.01 ms, 2201 KB | 1.65 ms, 240 KB | 34.01 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 6.7 s (338 pass, 0 fail) | - | - | - |
| 2026-12-24 | sensitive | d3987ee72 (sensitive-1b) | 27.06 | 0.42 ms, 55 KB | 25.27 ms, 2205 KB | 2.10 ms, 244 KB | 36.25 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - (first run on a stale binary; rebuilt: 345 pass, 1 skip, not timed) | - | - | - |
| 2026-12-24 | sensitive | 97a98453b (sensitive-1c1d) | 42.93 | 0.53 ms, 53 KB | 41.74 ms, 2198 KB | 5.49 ms, 242 KB | 56.74 ms, 4079 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-24 | sensitive | 5e31a2d12 (sensitive-s0) | 38.42 | 0.59 ms, 53 KB | 39.24 ms, 2208 KB | 3.32 ms, 242 KB | 68.65 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-24 | never-set | 6b6c61970 (never-set-final) | 12.24 | 0.23 ms, 53 KB | 14.92 ms, 2205 KB | 1.28 ms, 242 KB | 32.63 ms, 4080 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | 5.2 s (334 pass, 0 fail) | 78.8 s (red: Modules) | - | - |
| 2026-12-24 | never-set | 674828326 (never-set-stage3) | 41.42 | 0.65 ms, 53 KB | 36.58 ms, 2207 KB | 2.71 ms, 242 KB | 67.90 ms, 4079 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.2 | 8.2 s (326 pass, 2 fail) | 195.6 s (red: Modules) | - | - |
| 2026-12-24 | never-set | bcfd21e58 (never-set-stage1) | 41.27 | 0.53 ms, 53 KB | 48.91 ms, 2202 KB | 3.98 ms, 243 KB | 60.73 ms, 4079 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | (333 pass, 2 fail, rerun after a build) | 189.6 s (red: Modules,Runtime) | - | - |
| 2026-12-24 | never-set | 71cf00d89 (never-set-base) | 35.70 | 0.44 ms, 53 KB | 39.76 ms, 2202 KB | 3.23 ms, 246 KB | 54.06 ms, 4079 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-21 |  | a9c664818 (DD2G-a9c664818) | 2.99 | 0.16 ms, 52 KB | 13.81 ms, 2178 KB | 1.14 ms, 249 KB | 24.33 ms, 3934 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-12-20 |  | c39d37d0c (v77-B2-identity-immutable) | 2.68 | 0.16 ms, 52 KB | 14.64 ms, 2180 KB | 1.15 ms, 235 KB | 27.74 ms, 3673 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 2.1 → 2.1 → 2.1 → 1.1 | 6.1 s (320 pass, 0 fail) | 53.7 s (red: Modules) | 25.5 s | 10.1 s |
| 2026-12-20 |  | b60c9e301 (v77-A2-identity) | 20.20 | 0.15 ms, 51 KB | 13.42 ms, 2178 KB | 1.05 ms, 236 KB | 23.24 ms, 3606 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 2.0 → 2.1 → 2.1 → 1.1 | 7.6 s (320 pass, 0 fail) | 85.4 s (red: Modules) | 42.7 s | 12.5 s |
| 2026-12-20 |  | c7f3df741 (v77-B-identity-immutable) | 10.92 | 0.16 ms, 52 KB | 13.32 ms, 2184 KB | 1.08 ms, 237 KB | 22.82 ms, 3666 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 2.1 → 2.1 → 2.0 → 1.1 | 7.0 s (320 pass, 0 fail) | 66.5 s (red: Modules) | 41.6 s | 21.2 s |
| 2026-12-20 |  | 57c559f77 (v77-A-identity) | 34.96 | 0.26 ms, 51 KB | 14.72 ms, 2163 KB | 1.08 ms, 236 KB | 39.68 ms, 3603 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 2.0 → 2.1 → 2.1 → 1.1 | 6.0 s (320 pass, 0 fail) | 62.6 s (red: Modules) | 50.2 s | 24.8 s |
| 2026-10-30 | call-cost | 615f8a5b2 (call-cost-615f8a5b2) | 7.06 | 0.14 ms, 54 KB | 14.98 ms, 2179 KB | 1.17 ms, 238 KB | 21.20 ms, 3597 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-10-30 | call-cost | 9a96736d1 (call-cost-stage4) | 7.58 | 0.13 ms, 54 KB | 14.15 ms, 2203 KB | 1.00 ms, 246 KB | 20.79 ms, 3647 KB | 1.5 → 2.0 → 2.0 → 2.1 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-10-30 | call-cost | b274f0406 (call-cost-stage3) | 5.70 | 0.13 ms, 54 KB | 14.42 ms, 2194 KB | 1.05 ms, 284 KB | 21.29 ms, 3713 KB | 1.5 → 2.1 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-10-30 | call-cost | a62c2da21 (call-cost-a62c2da21) | 4.82 | 0.13 ms, 54 KB | 13.78 ms, 2206 KB | 1.06 ms, 306 KB | 21.14 ms, 3729 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-10-30 | call-cost | 1878bef03 (call-cost-stage2) | 17.80 | 0.33 ms, 54 KB | 29.41 ms, 2205 KB | 1.47 ms, 313 KB | 43.12 ms, 3743 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-10-30 | call-cost | 4dcfa3f36 (call-cost-stage1) | 7.42 | 0.13 ms, 54 KB | 15.19 ms, 2195 KB | 1.42 ms, 371 KB | 33.22 ms, 3832 KB | 1.5 → 2.0 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 | - | - | - | - |
| 2026-10-30 | call-cost | 77add2895 (call-cost-before) | 9.81 | 0.27 ms, 101 KB | 19.37 ms, 2260 KB | 1.76 ms, 441 KB | 24.14 ms, 3897 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.0 → 2.1 | - | - | - | - |
| 2026-10-29 | event-action | 86d90db97 (stage8) | 7.20 | 0.18 ms, 101 KB | 16.13 ms, 2267 KB | 1.48 ms, 441 KB | 21.96 ms, 3898 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-10-29 | event-action | 2d10af80f (event-action-4f960bba3) | 11.06 | 0.15 ms, 103 KB | 14.49 ms, 2366 KB | 1.60 ms, 524 KB | 23.33 ms, 4434 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-10-29 | event-action | 3266637da (event-action-3266637da) | 17.09 | 0.23 ms, 102 KB | 31.31 ms, 2361 KB | 6.34 ms, 549 KB | 57.14 ms, 4429 KB | 1.6 → 2.2 → 2.2 → 2.2 | 0.1 → 2.1 → 2.1 → 2.1 | - | - | - | - |
| 2026-10-29 |  | 6703697fb (runtime2-6703697fb) | 22.01 | 0.19 ms, 99 KB | 20.40 ms, 2349 KB | 2.12 ms, 496 KB | 35.74 ms, 3840 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | - | - | - | - |
| 2026-10-29 | snapshot | c1e1a9248 (snapshot-d4c2abe81) | 33.41 | 0.40 ms, 99 KB | 33.00 ms, 2353 KB | 3.61 ms, 496 KB | 56.76 ms, 3814 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 2.6 → 1.9 | - | - | - | - |
| 2026-10-28 | snapshot | 59762dfb1 (snapshot-fa88b00f8) | 8.53 | 0.14 ms, 99 KB | 13.38 ms, 2347 KB | 1.44 ms, 496 KB | 19.65 ms, 3844 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | - | - | - | - |
| 2026-10-28 | snapshot | abe3a45f3 (snapshot-1268c81f7) | 3.23 | 0.13 ms, 99 KB | 13.70 ms, 2352 KB | 1.40 ms, 539 KB | 19.21 ms, 3885 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | 4.0 s (301 pass, 0 fail) | 60.7 s (red: none) | - | - |
| 2026-10-28 | snapshot | 7ed837a05 (snapshot-fdc1270f2-birth) | 3.05 | 0.14 ms, 99 KB | 14.42 ms, 2336 KB | - | - | - | - | - | - | - | - |
| 2026-10-28 | snapshot | 92a556872 (snapshot-0cd33f185-request) | 13.59 | - | - | 2.21 ms, 518 KB | 31.90 ms, 3813 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 2.6 | - | - | - | - |
| 2026-10-28 | snapshot | 0cd33f185 (snapshot-0cd33f185) | 2.74 | 0.15 ms, 99 KB | 20.43 ms, 2332 KB | 1.99 ms, 518 KB | 20.50 ms, 3828 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | 5.1 s (300 pass, 1 fail) | 77.1 s (red: none) | - | - |
| 2026-10-28 |  | 6fa2f5d87 (snapshot-6fa2f5d87-birth) | 2.77 | 0.15 ms, 100 KB | 19.68 ms, 2310 KB | - | - | - | - | - | - | - | - |
| 2026-10-28 |  | 4da6a1e58 (snapshot-4da6a1e58-birth) | 2.93 | 0.17 ms, 115 KB | 19.03 ms, 2309 KB | - | - | - | - | - | - | - | - |
| 2026-10-28 | snapshot | 1314cd233 (snapshot-1314cd233-birth) | 2.34 | 0.15 ms, 115 KB | 18.73 ms, 2309 KB | - | - | - | - | - | - | - | - |
| 2026-10-28 | snapshot | ab239e127 (snapshot-quiet-HEAD) | 2.61 | 0.15 ms, 115 KB | 18.89 ms, 2309 KB | 1.95 ms, 537 KB | 23.13 ms, 3555 KB | 1.6 → 2.0 → 2.0 → 2.0 → 1.8 | 0.1 → 1.9 → 1.9 → 1.9 → 1.1 | 4.7 s (301 pass, 0 fail) | 43.2 s (red: none) | - | - |
| 2026-10-28 | snapshot | 35c1b3377 (snapshot-35c1b3377) | 9.08 | 0.15 ms, 115 KB | 19.74 ms, 2308 KB | 2.68 ms, 537 KB | 19.25 ms, 3563 KB | 1.6 → 2.0 → 2.0 → 2.0 → 1.8 | 0.1 → 1.9 → 1.9 → 1.9 → 1.1 | 5.0 s (299 pass, 2 fail: a binary not yet rebuilt for the tip; rebuilt, 307 pass, 0 fail) | 115.4 s (red: none; load 9–14, time void) | - | - |
| 2026-10-27 | snapshot-7c-wip | 23d61537b (snapshot-recheck) | 2.70 | 0.16 ms, 107 KB | 19.00 ms, 2312 KB | 2.03 ms, 529 KB | 20.25 ms, 3785 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | 4.8 s (298 pass, 2 fail) | 73.0 s (red: Wire,Runtime) | - | - |
| 2026-10-27 | snapshot-7c-wip | d119e797f (snapshot-7c-wip-calm) | 2.88 | 0.16 ms, 110 KB | 22.52 ms, 2493 KB | 2.11 ms, 578 KB | 22.65 ms, 4076 KB | 1.7 → 2.1 → 2.1 → 2.1 | 0.1 → 2.0 → 2.0 → 2.0 | 6.9 s (298 pass, 3 fail) | 51.5 s (red: Wire,Data,Runtime) | - | - |
| 2026-10-27 | snapshot-7c-wip | d119e797f (snapshot-7c-wip) | 9.46 | 0.16 ms, 110 KB | 28.16 ms, 2495 KB | 2.65 ms, 583 KB | 22.31 ms, 4083 KB | 1.7 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 2.0 → 2.0 → 2.0 → 1.1 | 4.8 s (298 pass, 2 fail) | 110.1 s (red: Wire,Data,Runtime) | - | - |
| 2026-10-26 | windows | 149256d61 (windows-tip) | 2.91 | 0.14 ms, 109 KB | 18.93 ms, 2392 KB | 1.84 ms, 543 KB | 17.92 ms, 3839 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 1.9 → 1.9 → 1.9 | 4.5 s (298 pass, 1 fail) | 41.8 s (red: Wire) | - | - |
| 2026-10-25 | decider-key | 8786cc08d (decider-key-tip2) | 2.97 | - | - | - | - | - | - | - | 40.6 s (red: Wire) | - | - |
| 2026-10-25 | decider-key | 8786cc08d (decider-key-tip) | 2.85 | - | - | - | - | - | - | 4.5 s (297 pass, 1 fail) | 68.9 s (red: Wire) | - | - |
| 2026-10-25 | json-lines | 9ed572965 (json-lines-tip) | 2.85 | - | - | 1.79 ms, 538 KB | 17.51 ms, 3865 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.0 → 1.9 → 1.9 | 4.5 s (297 pass, 1 fail) | 41.7 s (red: Wire) | - | - |
| 2026-10-25 | bugs | ad0caedd7 (bugs-tip) | 2.88 | 0.14 ms, 109 KB | 18.45 ms, 2406 KB | 1.85 ms, 543 KB | 17.61 ms, 3857 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 2.0 → 1.9 → 1.9 | 4.5 s (294 pass, 1 fail) | 45.2 s (red: Wire) | - | - |
| 2026-10-25 | packages | 1510726b5 (packages-13) | 2.25 | - | - | - | - | - | - | 4.4 s (292 pass, 1 fail) | 84.7 s (red: Wire) | - | - |
| 2026-10-25 | packages | 1435afbf8 (packages-tip) | 2.73 | 0.14 ms, 109 KB | 17.07 ms, 2358 KB | 1.85 ms, 539 KB | 17.02 ms, 3821 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 1.9 → 1.9 → 1.9 → 1.1 | 5.4 s (298 pass, 1 fail; run by hand after the bench, the one run with the OpenAI key) | 39.7 s (red: Wire; the bench's own sweep ran with no key, so Modules' 80 mocked-LLM tests were red with MissingLlmKey: rerun with a dummy key, Wire's six only) | 30.9 s | 8.3 s |
| 2026-10-25 | fast-apps | 2401279ed (review7-after-restore) | 2.81 | - | - | - | - | - | - | 5.3 s (298 pass, 1 fail) | 40.5 s (red: Wire) | 75.7 s | 8.6 s |
| 2026-10-25 | fast-apps | 2401279ed (review7-tip: birth, request and held are valid; `plang --test`, sweep and build ran on a stale restore, 9.0.2 in the test projects' assets, and are void: see the next row) | 2.49 | 0.14 ms, 110 KB | 17.90 ms, 2358 KB | 1.82 ms, 540 KB | 16.68 ms, 3821 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 1.9 → 1.9 → 1.9 → 1.1 | 5.2 s (0 pass, 0 fail) | 34.9 s (red: Modules,Types,Wire,Data,Generator,Runtime) | 162.5 s | 9.2 s |
| 2026-10-25 | fast-apps | fb4e80b9d / d050b9f50 (builds only, 5 runs) | 2.9 at start | - | - | - | - | - | - | - | - | 33.8–53.8 s (93.4 once beside a neighbour's build) | 9.5–14.9 s (22.7 once) |
| 2026-10-25 | fast-apps | d050b9f50 (review5-d050b9f50) | 12.71 | 0.27 ms, 110 KB | 29.83 ms, 2360 KB | - | - | - | - | - | - | 98.3 s | 15.6 s |
| 2026-10-25 | fast-apps | dec53e6c4 (review4 N1) | 2.59 | 0.15 ms, 110 KB | 18.62 ms, 2359 KB | - | - | - | - | - | - | - | - |
| 2026-10-25 | fast-apps | d1fb4dd29 (review4-build-rerun) | 13.66 | - | - | - | - | - | - | - | - | 74.9 s | 9.1 s |
| 2026-10-25 | fast-apps | d1fb4dd29 (review4-02aff152e) | 16.25 | 0.14 ms, 110 KB | 18.48 ms, 2488 KB | 1.85 ms, 541 KB | 16.56 ms, 3720 KB | 1.6 → 2.1 → 2.1 → 2.1 → 1.9 | 0.1 → 2.0 → 1.9 → 1.9 → 1.1 | 5.6 s (298 pass, 1 fail) | 37.3 s (red: Wire) | 90.5 s | 79.4 s |
| 2026-10-25 | fast-apps | 26c9e0b9c (stage6-after) | 15.83 | - | - | - | - | - | - | - | - | 87.9 s | 11.8 s |
| 2026-10-25 | fast-apps | 37501ee53 (stage6-packages) | 20.87 | - | - | - | - | - | - | - | - | 65.4 s | 10.6 s |
| 2026-10-25 | fast-apps | f4f754455 (stage6-before) | 9.89 | - | - | - | - | - | - | - | - | 45.9 s | 11.5 s |
| 2026-10-25 | fast-apps | cc78ec913 (stage5) | 2.9 | 0.15 ms, 128 KB | 18.4–20.2 ms, 2.36 MB | 2.0–2.3 ms, 0.60 MB | 17.2–18.3 ms, 3.6–3.9 MB | 2.4 → 3.0 → 3.0 → 3.0 → 2.6 | 0.9 → 2.8 → 2.7 → 2.7 → 1.7 | 4.7–5.6 s (298 pass, 1 fail, 3 stale) | 40.6–54.7 s (red: Wire) | - | - |
| 2026-10-24 | fast-apps | 013396728 (stage 0) | 1.3 | - (no door) | 27–32 ms, 5.2 MB | - (no door) | 22 ms, 6.6–6.8 MB | - | 0.9 → 45 → 87 → 130 (no rest) | 17–27 s (294 pass, 1 fail, 3 stale) | 103–136 s (red: Wire) | - | - |

**Held memory is read inside the tool's own process**, which holds less than the test host the earlier bench ran in: the
tool's absolute MB are about 0.5–0.9 MB under stage 5's (the shape, flat or not, is the same). Compare a tool row with
tool rows; the first tool row below the stage rows is the calibration.

Stage 0 and stage 5 are from `.bot/fast-apps/tester/baseline.md` (three rounds each, a range where the rounds differ;
built by the earlier bench in `.bot/fast-apps/tester/bench/`). Their build columns were not measured. Rows from
`Tools/Bench/run.sh` give one number per column, not a range.
| 2026-10-27 |  | d72538402 (base-d72538402) | 2.47 | 0.16 ms, 109 KB | 23.88 ms, 2387 KB | 2.15 ms, 542 KB | 21.81 ms, 3841 KB | 1.6 → 2.1 → 2.1 → 2.1 | 0.1 → 1.9 → 1.9 → 1.9 | - | - | - | - |
| 2026-10-28 | snapshot | 6e9db97b4 (snapshot-6e9db97b4-request) | 2.76 | - | - | 1.94 ms, 519 KB | 19.49 ms, 3829 KB | 1.6 → 2.0 → 2.0 → 2.0 | 0.1 → 1.9 → 1.9 → 1.9 | - | - | - | - |
