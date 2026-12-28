# 7f2b68f8f: the set the refusal asks for is taken

Verdict: **NEEDS WORK** (coder).

## A set that overwrites a variable the step only reads now builds, unasked
`goal/step/list/this.cs` (`Unused`) allows `variable.set` on the step, and `goal/step/pick/list/this.cs` (`Agree`) then skips it: the decider is no longer asked. That question was the one check standing between `add %price% and %tax%` and an answer that writes the sum into `%price%`.

Probe, through the real build with the writer and the decider mocked. Step: `add %price% and %tax%`. Round 1 answers `math.add`, round 2 adds the set.

| round 2 adds | on 7f2b68f8f~1 | on 7f2b68f8f |
|---|---|---|
| `variable.set(Name=%price%, …)` | decider asked, refused (the mock says no) | **builds**, decider not asked |
| `variable.set(Name=%total%, …)` | refused: `%total%` isn't in the step | refused the same |

The plan says the refusal must not make the writer change a variable the step only reads. The refusal's text says "Never set a variable the step only reads"; nothing now holds the writer to it. The program then changes `%price%` without a word.

No check can tell this from the step's words, so the decider has to keep being asked. An allowed action could go to it as a question that says why the set is there, and not be skipped. The new test `TheSetTheRefusalAsksFor_IsTaken_ThoughTheDeciderDidNotPickIt` pins that it isn't asked, so it changes with the fix. The builder's measuring on this hash counts answers that build, so a set of a read variable counts there as a success.

## Otherwise
`Allow` is internal, no core member. The allow holds for any place in the step (main, inside, held) and for any variable the step names.

## 425b57f0a: fixed, one small thing to change

Same probe: `set %price% = %!data%` is now refused ("your answer changes %price%, which the step only reads"), `%total%` still refused as not in the step. The mock gives the new question no answer, which refuses; a yes is the coder's and the test designer's tests.

**NEEDS WORK (small): `IsKept` reads a reference by hand.** `goal/step/pick/list/this.cs`: `action["Value"]?.Value?.ToString()?.Trim('%', '"')` compared with `"!data"`, and the set's `Name` trimmed the same way. CLAUDE.md: ask the parser or the value, never a hand scan, never `ToString()` for a value's text. It also takes the literal text `"!data"` for the answer. The question "is this `%!data%`" is already answered by the value's references: `goal/step/action/list/this.Route.cs` (`property.Value?.Variable`, `IsData`). One answer for both, on the action or its list (pattern 12).

**Left as before:** when the decider itself lists `variable.set` for the step, nothing is asked, so there the same overwrite still builds. The coder says so; decision 19 is about the set the build asks for.
