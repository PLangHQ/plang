# tester v1 — schema

Parent: runtime2 (merge-base a9fe0e380). Runs were made between 330361317 and aaa2598ed, as said at each.

All sessions were restarted after these runs. The run logs and the first `plan.md` were not committed and are gone;
every number below is as it was read from the run at the time. The gate is not run yet.

## What was run

| What | At | Outcome |
|---|---|---|
| 46 plang test goals against their built files (reading) | 330361317 | one built wrong (`EachRowIsAnOrder`, known) |
| the two weak goals as at ab16e5dc5, `as` binding the value as it was | 4ee1e9ad6 | both stayed green (findings 3, 4) |
| C# schema tests, Debug | 4ee1e9ad6 | 2510: 2507 pass, 1 fail, 2 skipped |
| C# schema tests, Release | 4ee1e9ad6 | 2510: 2508 pass, 0 fail, 2 skipped |
| `test/plan/schema`, unchanged | fbd27a6fa | 46 of 46 |
| the same, `as` binding the value as it was | fbd27a6fa | 33 red, 13 green |
| llm plang tests, the answer not made its type | fbd27a6fa | 7: 4 pass, 3 fail |

Machine load was 27 to 38 during the C# runs.

## What was turned off (each temporary, each reverted)

| Cut | Where | Red |
|---|---|---|
| a shaped type makes nothing | `module/variable/set.cs` | see above |
| the llm's answer not made its type | `module/llm/code/OpenAi.cs` | `AShortFormAnswer`, `AReviewOfAFilesShape`, `WriteToAsASchema` |
| dates hash alike | `type/rule/same.cs` | `S219b_Dates`, see finding 7 |
| out of stack answers no problem (before 225) | `type/schema/make/this.cs` | row 38: 10 (Debug), 11 (Release), see finding 9 |
| the validator is handed the text | `OpenAi.cs` | 1 (`S614`) |
| a kept answer restored without its type | `OpenAi.cs` | 3 |
| a continued query doesn't take the schema | `OpenAi.cs` | 3 |
| `RawResponse` not masked | `OpenAi.cs` | 9 |
| the schema left out of the cache key | `OpenAi.cs` | 0, rightly: its text is in the messages, which are keyed |
| unread json pasted to depth 58, not 32 | `type/item/kind/json/source.cs` | 6 `S525a` cases |
| a kept value's file is read whether or not it may be | `type/schema/list/this.cs` (`At`) | 1 (`S521`) |
| `is` looks on the disk for a word from anywhere | the same (`Has`, a file's name) | 5 (`S45w` and one `Mine_`) |
| an unopened type no longer counts as maybe secret | the same (`IsSecret`, `schema.IsAddress`) | **0 of 2514** (finding 10) |

The llm cuts ran 229 llm and schema cases; 229 passed unchanged.

## Findings

1. `test/plan/schema/.build/start.pr` was stale: three calls of `start.goal` missing. Fixed since (fbd27a6fa).
2. A built file with no goal (`adefaultfillsandanextrafieldstops.test.pr`). Removed since.
3. `AFieldTheSchemaDoesntHave` stayed green with `as` doing nothing. Proven. Mended since.
4. `WrittenAsPlainData` the same. Proven. Mended since.
5. `write out %form%` and http as plain data had no plang test; the rows for `phnoe` and for a later `age` asserted
   only the field's name. With the test designer; `S239` covers http in C#.
6. `S219a_WholeNumbersThatLandTogether` failed once in Debug (`TimeoutException`) in the full schema run. Alone, the
   uniqueness cases pass and the slow ones take 0.5 to 1.2 s. A false red under load.
7. `S219b_Dates` has little room the other way. With one hash for the chosen dates it is red 10 of 10, but the fault
   takes 9.1 to 22.3 s in Release (28 to 53 s Debug) against a floor of 6 s, at load 15 to 25. A machine about twice
   as fast would pass it in Release. Not measured idle.
8. `S59`'s byte limits no longer tell one object per field. Measured, 3 runs each:

   | | Debug | Release | limit |
   |---|---|---|---|
   | read | 760 | 0 | 896 |
   | write | 4032 | 1272 | 4048 |
   | row | 3482 | 2142 | 3911 |

   Only the Debug write limit still holds.
9. `S838_AWrongValue_IsTakenByNoShape`, the sweep of 231, is green in Debug with the old answer (2 of 2), red in
   Release (3 shapes). Row 38 as a whole is red in both. By reading: it counts any failed step as "not taken" and
   never asks the error's key.
10. Minor. `type/schema/list/this.cs`, `IsSecret`: no test holds `schema.IsAddress ||`. It is asked by the llm's
    `Raw` (which opens its type first) and by `enum`'s message. I have not found a program that reaches it, so it may
    be dead or untested.

## Added after the restart, at c1885a839

| Cut | Where | Red |
|---|---|---|
| a bare word from anywhere is looked for on the disk (`isStep` gone) | `type/schema/list/this.cs`, `Has` | 3 of 2514 |
| a write that would lose a sent field is taken | `type/schema/make/this.cs`, `Lost` | 13 of 2514 |

The architect's answer on finding 10: it stays, no test is owed.

The coder saw `FortyDeep_AsJsonsText_AnswersAtOnce` pass its 10 s limit under load (green alone, 22 of 22): another
time limit that stands on the machine, to look at in the gate.

## The first cuts for speed (read, one checked by running)

They hold. One note, not a finding: at 2,000 deep, where a walk that isn't stopped would end the process, `S834` now
tries 3 ways of the chain (1 at build) instead of all; every way is still refused just past the limit.

## The gate, on 16d6702a6

`./dev.sh full`: every C# project 10,537 cases, 10,502 pass, 1 fail, 34 skipped. The one is
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red when run as root, older than the branch.
`plang --test`: 395, 394 pass, 0 fail, 0 stale, 1 skipped. The tree was clean after it.
The schema C# tests in Release: 2514, 0 fail, 2 skipped.

No `coder/baseline-failures.txt` on the branch (a process gap); the one red name was judged by its age.

## 6 to 9 again, each with its fault put back (all reverted)

| Finding | Fault | Debug | Release |
|---|---|---|---|
| 6 `S219a` | a long hashed by its own `GetHashCode` | red 2 of 2 | red 2 of 2 |
| 7 `S219b_Dates` | chosen dates given one hash | red 2 of 2 | red 2 of 2 |
| 8 `S59` read | one object per field read | 784 against 772, red 3 of 3 | not asked |
| 8 `S59` write | one object per field written | 4056 against 4044, red 3 of 3 | not asked |
| 8 `S59` row | one object per field read from json | 3531 against 3507, red 3 of 3 | not asked |
| 9 `S838` | out of stack answers no problem | red 2 of 2 | red 2 of 2 |

All are mended. With its limit raised to 60 s the faulted dates case took 23.5 s end to end in Release (load about 8),
against a limit of 6 s. `S59`'s limits are Debug's numbers, where the sweep runs; in Release they are far above what
is allocated and tell nothing, as finding 8 measured.

The random sweeps cut to 60 files: the dropped-field cut (`Lost`) is still 13 red, `S308o` and `S308p` among them.
The plan's index: 46 steps, each calls the goal its text names.

## Coverage

`coverage.json`: 93.4% of the lines (11,230 of 12,018) of the changed `PLang` files, the six C# projects together,
`plang --test` not counted. No changed file with lines is left unrun; 3 have no lines in the report.

## Left, minor

10. `IsSecret`'s `schema.IsAddress ||` is held by no test. It stays (the architect's answer).
11. Three cases still wait 10 or 20 s: `SchemaPartEdgeTests.cs:429`, `SchemaChoiceEdgeTests.cs:184`,
    `SchemaChoiceTests.cs:149`. The other limits of this kind are 60 s now; these could go red under load.

## Not run

- Timings on an idle machine.
- A later write beyond the one cut above.

## Verdict

Pass.
