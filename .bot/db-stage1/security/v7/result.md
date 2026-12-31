# Security v7: run 4 of stage 1, judged 5fdba9d95

**Verdict: PASS.** No critical or high. semgrep isn't installed, so the static rules didn't run.

## The brief's points

| Point | Result |
|---|---|
| The file | A select on no database reads an empty one in memory and makes nothing. A linked `-wal`, `-shm` or `-journal` is refused. |
| The marks table | Probed through `db.select`, `db.insert`, `db.create`: direct, quoted and `main.` names, `count(*)`, joins, subquery, CTE, `pragma_table_info`, views made over it, a foreign key into it. All refused. `create table plang_setup` only warns and makes nothing. |
| `create` outside Setup | The run lies on Setup's own goal frame, set only by `setup.Start`. A called goal, an event's goal and a sent goal named Setup don't have it (read; `SetupRunTests` asserts `CreateOutsideSetup`). |
| `json_each` | Used once before the authorizer is set. It and `json_tree` only parse the text given. |
| The five seconds | Limits the time, not the memory: finding 5. |
| Ids | One counter per process, compare-and-swap. Ten bits tell processes apart, so two processes can rarely make the same id in one millisecond; the insert then fails on the key (decision 22, not filed). |
| `[Implied]` on `Sql` | A variable in `Sql` is still refused at run time and `RawText` is what runs, so no value is spliced in. The authorizer bounds what the SQL does. One gap, finding 6. |

## Open

- **5 (low, medium at run 7):** rows read ahead have no byte limit. An endless view with 10 MB values passed 3 GB after
  708 ms; small rows reached 887 MB in the 5 s. Measured in the C# test host on planghost.
- **6 (low):** a builder-written `insert or replace` deletes rows the list never sees.
- **2 (low, latent):** temp pragmas, for `query` (run 5).

## Tests run here

`SqlConnectionTests` 26/26 and `SqlGateTests` 3/3 pass. Red: `SetupRunTests` 5, `DatabaseRunTests` 3,
`SelectReadingTests` 2, `SqlAllowListTests` 16. The `SqlAllowListTests` ones read are `Not implemented` stubs, and the
coder's gate reports no red that wasn't in the baseline. The probe test file was removed; no production source was
edited. The full gate and `plang --test` weren't rerun.
