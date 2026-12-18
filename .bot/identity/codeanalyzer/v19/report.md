# codeanalyzer v19 — fe0a60cde (stage 3, the v18 fixes), at fe0a60cde

Verdict: **PASS** with notes. One pin owed (a CLI value holds no variable). Bench for stage 3 still owed.

1. `App()` answers `data` holding the app, or the refusal: no tuple. The cast `(app)(await made.Value())` is the owner of the Data reading what it put there, not a courier opening a value mid-flight: not a broken seal. App is not `ICreate`, so `data<app>` would be a locked-core addition: right to stay. `App()` has Start as its production caller and two test callers (`Shared/Line.cs`, `StartTests`): it is the door the tests use to see an app made but not run; kept for that, and Line.cs repeats the same cast. Fine.
2. NotAFolder, once, in `app`'s birth (`path is not path.file` → AppException). `Location` on the base path answers `this` (`path/this.Authorize.cs:109`), so it cannot tell a url from a folder; the check at birth is the one door. The type check in the core's ctor is the refusal itself (a cast whose failure is the answer): acceptable; `start.cs` no longer checks it.
3. `IMode`: debug, test and build settings answer their word and `Meant`; `actor.setting.Mode(word)` is a lookup of the class by the word it declares, as `Class(address)` is a lookup by address: one answer per question, not a fork. Notes: (a) `Where(IsAssignableFrom(IMode)).Select(Default).OfType<IMode>()` filters twice; (b) it makes a default of each of the three mode classes on every call, and it is called per `--` flag and again in Apply's `Written`/`On` (each mode word, more than once per line): cache the word → class beside `_classes`; (c) the interface scan is the class declaring itself, fine.
4. CLI values hold no variable. Throwaway C# probe (announced, deleted, tree clean): a line `Start.goal a=%y% b="%y%" c=["%y%"] d={"k":"%y%"}` read through `Line.App` → every value read back with `HasVariable=False` (a text, a list, a dict): literal, as it should stay. No test pins it. Add one (a line value written with `%y%` stays literal text; nested in a list and a dict).
5. 105: `Shown(index, context)` on the base list is `private protected`; the two `At` overrides are one line each; the layer is `module/layer/this.cs`: done. Surface golden unmoved.
6. Nit: `Json(raw)` in the line reader uses `catch (JsonException)` to answer "is it json": the json kind's Parse throwing is the only way it says no; fine until it answers a Data. The held parts (the `--`/`=`/goal split, one-goal, case-twice refusals, `IsProperty`, `IsSettingPath`, `Refused`, `Key`) are Ingi's.

## Sweep
Modules baseline red only; Types, Wire, Data, Generator, Runtime green; `plang --test` (PlangConsole rebuilt) 324 / 323 / 0 fail / 1 skipped.
## Bench
Not yet: load 17. A = 356cf672d (stage 3's parent), B = fe0a60cde, A B A B; a watcher wakes me under 3.

## Addendum — a miss in the stage 3 review
`Tools/Bench` did not build at the stage 3 tip (78f11bac2): `born/this.cs:15,23,24` call the removed `app` constructors (3 errors). My v18/v19 reviews ran the C# sweep and `plang --test`; neither builds `Tools/Bench`, so I missed a project that failed to compile. Going forward a review that touches a constructor greps every project outside the sweep (`Tools/*`, `PlangConsole`) for the old signature, or builds them. Baseline A (356cf672d) ran twice: sub birth 54 KB, root birth 2149/2152 KB, sub request 237 KB, root request 3591/3579 KB, held flat; B waits on the port.
