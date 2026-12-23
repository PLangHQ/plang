# The builder's known misbuilds, measured again on gpt-6-luna (cleanup-errors, binary built from the tree; fresh builds, cache skip, scratch apps)

Script: `Tools/Build/measure-misbuilds.sh` (RIGHT = every expected shape in the built goal and none forbidden; the committed tests' cases are RIGHT when the formal equals the committed, known-right .pr). The whole step is judged.

| step (backlog entry) | then (nano) | now (Luna) | whose miss | what it built now |
|---|---|---|---|---|
| bare `remove %x%` | file.delete 5/5 | **5/5 variable.remove(Name=%x%)** | – | decider: variable.remove 0.97, file.delete 0.25 |
| `clear %x%, write to %y%`, %x% a list | variable.clear + output.write + set, 3/3 | **0/8 right**: list.remove(ListName=%x%, Value=null) 3, list.query(List=%x%, Query={}) 1, StepBroken 3, not built 1 | decider | the decider never lists variable.clear; it scores list.query / list.remove 0.93–0.96 (module list 0.72–0.85), the writer follows; no output.write any more |
| `clear %x%, write to %y%`, %x% text | – | 3/3 `variable.set(Name=%x%, Value=""|null)` + `variable.set(Name=%y%)`; no variable.clear, no output.write | decider offers output.write 0.76–0.81 (possible), the writer drops it | what the step says; I judged it by what it does, not the old shape |
| `…, return it` (os/always/yes handlers) | 4/5, 3/5, 1/5 | 3/3 `goal.return(Data=%!data%)` in both branches | – | – |
| the os PermissionDenied event | 3/5 | **2/3** (CORRECTED 2026-12-23: this said 3/3 exact; my comparison cut nested values at 80 characters and hid a wrong build). Build 1: first answer `permission.request(Error=%!error%)` (right) refused by the check "holds permission.request, which is not listed; only goal.call may be held without being listed"; the retry wrote `goal.call(Name="RequestPermission")`, which built with no warning. Builds 2 and 3 equal the committed .pr | the decider listed only on.event 0.97 and on.error 0.84; the refusal then taught goal.call | – |
| `call Process, as system` loses its Actor (OtherActorDoesntSee) | about 2/3 | 3/3 equal to the committed .pr | – | – |
| AfterEachLlmQuery | 2/3 | 3/3 | – | – |
| EachFileAction | 2/3 (0/6 without examples) | 3/3 | – | – |
| NamesAFolder (`before each goal in api/*`) | whole step 4/6 | 3/3 `%!app.goal["api/*"].on.start%`; the goal calls differ from the committed .pr only by its app-root prefix (`api/One` for `/app/goal/pattern/NamesAFolder/api/One`) | – | – |
| `write %message% to echo` | can build without a channel | 3/3 `output.write(Data=%message%, channel=echo)` | – | – |
| `call Early done=true, write to %got%` | saved as the goal name `Early done=true` | 3/3 `goal.call(Name=Early, Parameter=[done=true])` | – | – |
| two on-error clauses on one line | StepsBroken | 3/3 built (`on.error` x2, or one `on.error` holding both) | – | – |
| `ask the model "Say ok", write to %reply%` | prompt built as `Model` | 3/3 `llm.query(Message=[user: Say ok])` | – | – |
| `call tools/Shout` | saved as `Shout` | 3/3 `Name=tools/Shout` | – | – |
| `drop the empty ones` | no `Empty` | 3/3 `Empty=drop` | – | – |
| DurationPartsAndCompare step 0 | `test.tag + output.write + goal.call(itself)` | 3/3 `test.tag(Tags=["skip"])` alone | – | – |
| `write out "…%!llm.decider.setting.key%"` | failed to build | 3/3 built, `output.write(Data=…%…%)` | – | – |
| BareLiteralJudgedByForm | one plang fail (not a build fail) | 3/3 the same shape: `variable.set(…2026-01-01…, Type={"name":"date"})` and `Type=duration` for PT30S, `2.0` with no Type | writer: the decider gives variable.set 0.99 and no type; the writer adds `Type` the step never wrote | the committed .pr holds no Type there. I did not run the built test |

## The misses' raw material

`clear` (list), the decider's line and the writer's answer, each build:
1. `list.query 0.94 (module list 0.77), variable.set 0.93` -> first answer `variable.set(Name=%x%, Value=[]); variable.set(Name=%y%, …)`, retried to `…; list.query(List=%x%, Query={})`; built StepBroken.
2. `variable.set 0.95, list.query 0.93 (module list 0.72)` -> `list.query(List=%x%, Query={}); variable.set(Name=%y%…)` then `variable.set(Name=%x%, Value=[]); …` after a retry.
3. `list.remove 0.95 (module list 0.85), variable.set 0.94` -> `list.remove(ListName=%x%, Value=null); variable.set(Name=%y%…)`.
4. `variable.set 0.94, list.query 0.94 (module list 0.85)` -> `list.query(List=%x%, Query={})`, then `variable.set(Name=%x%, Value=[]) …`; built StepBroken.
5. `variable.set 0.94, list.remove 0.94` -> `list.remove(ListName=%x%, Value=null); …`.
(`variable.clear` is "remove all variables from the current scope", so the old build `variable.clear` for `clear %x%` would have cleared every variable.)
Cost per build: 4,254–5,508 prompt tokens, 766–2,168 completion tokens (Luna's thinking), 7–18 s, $0.0006–0.0013.

`BareLiteralJudgedByForm`, raw answer for step 0 (same for the three builds):
`[0] variable.set(Name=%birthday%, Value="2026-01-01", Type={"name": "date"}, Default=false)`
decider: `variable.set 0.99 [Name=%birthday%, Default=false] => formal: variable.set(Value, Name=%birthday%, Default=false, Type?)`.
