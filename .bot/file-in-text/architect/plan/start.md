# file-in-text

Three small things about a file and a folder: what they show inside a text, what a folder shows anywhere, and what `exists` asks.

**Status, 2026-12-29, 19:40:** the tests are in and red (f6b4520f4), the coder's trace is read. Parts 1 and 2 and the one evaluator are being built. Part 3's shape changed after the trace (decision 6, with Ingi's yes); its words are being measured.

**The lighter way:** tests first, one review at the end, two hours. Security isn't needed: everything goes through the path's own permission check, as today. What `exists` answers for a refused path is decision 10.

## Why

```
- read 'a.txt', write to %content%
- ask llm "Summarize this: %content%", write to %summary%
```

The llm gets `Summarize this: /a.txt`. A text puts in a file nobody has read yet as its path. Once a step has used `%content%`, the same line gives the content. It has been so since October at least.

A folder does the same with its path and its file names. And `if %file% exists` says yes to a path whose file is gone, since it only asks whether the variable is there.

## What the developer sees

### Part 1: a file in a text

| Step, after `read 'a.txt', write to %c%` | Today | After |
|---|---|---|
| `set %t% = "got: %c%"` | `got: /a.txt`, or the content once something has used `%c%` | `got:` and the content |
| `write out "got: %c%"` | the same | the content |
| the file is gone since it was read, or can't be read (a missing one stops at the `read` itself) | `got: /a.txt` | the step stops with the file's own error |
| `"%c!path%"` | `/a.txt` | the same |
| `"src: %photo%"`, an image | `src: /p.png`, or `src: [70 bytes]` once used | `src: [70 bytes]`, as `write out %photo%` shows; the path is `%photo!path%` |

The rule: **a text shows what `write out` shows.**

### Part 2: a folder is its path

| Step, after `read folder 'box', write to %dir%` | Today | After |
|---|---|---|
| `write out %dir%` | the file names | `/box` |
| `"at: %dir%"` | `at: /box`, or the names once something has looked inside | `at: /box` |
| `save %dir% to 'x.txt'` | the names | `/box` |
| `save 'hi' to "%dir%/b.txt"` | works until something has looked inside | works |
| `list files in %dir%`, `delete %dir%`, `copy %dir% to 'c'` | **an error**, `Cannot convert directory to path` | the names; the folder, as `"%dir%/"` gives today |
| `if %dir%`, the folder is gone since it was read | an error | no, as for a path |
| a folder saved to a `.plang` file and read back | an error, `a directory is not made from a list` | the folder |
| `if %dir% contains "a.txt"`, `if %dir% is empty` | ask what is in it | the same |

The path is from the app's root, so it starts with `/` (Ingi).

### Part 3: `exists`

| Step | Today | After |
|---|---|---|
| `if %path% exists`, the file is on the disk | yes | yes |
| the same, the file is gone | **yes** | no |
| `if %file% exists`, a file that was read but not used, now gone | yes | no |
| `if %url% exists` | yes | asks the server (HEAD) and reads nothing |
| `if %order% exists`, holding a dict, 0, "" or nothing | yes | yes |
| `if %order% exists`, never set | no | no |
| `if %path% is set`, `if variable %path% exists` | yes | yes, whatever is on the disk |
| `if 'a.txt' exists` | asks the disk | the same |
| `assert %path% exists` | asks the variable | the same as in an `if` |

## How it works

### Part 1

`Rendered` in `type/item/text/this.cs` writes each variable with `bound.Output(w)` and nothing before it. The channel and the Out view open a value before they write it (`item.Open`). The text does the same, in the same place, once for each variable. A value that can't be opened stops the render with its own error, as one that can't be read does today.

`Open` is there for every value already (content, image, an unread literal). Nothing is added.

**Traced** (the coder, 2026-12-29): `Rendered` is the only place that puts in the path. A dict or a list with the file in a row, `join`, a screen's template and a whole message all give the content already. Nothing in `os/` counts on the path. In a program, `copy 'a.txt' to "%c%.bak"` makes `a.txt.bak` today, and `HELLO.bak` once `%c%` has been used; after this it's always the second, and the first is written `"%c!path%.bak"`.

### Part 2

A directory writes its path and opens nothing. So `Listed`, its own `Open` and its `Value` go (traced: nobody else needs them); `List(context)` stays, and `contains` and `is empty` ask it. An option that takes a path takes a folder's path: one arm in `path`'s own `Create`. What a folder writes it reads back: a text, in `directory`'s own `Create`. A **file** given to an option that takes a path gives its content today (`copy %c% to 'b.txt'` answers `Not found: /HELLO`); that is not changed here (backlog, Ingi's), since a file may well hold a path. What it has listed is kept or not as today. By reading, `foreach %dir%` gives the folder itself once, not its files (`EnumerateItems` in `data/this.cs`); that is as it is today and isn't changed here.

### Part 3

Today `exists` and `is set` are built as one action, `variable.exists`. If that action asked the disk, `if %path% is set` would say no for a missing file. And `if %output% is not set, set %output% = 'result.txt' as path` would throw away the path a caller chose, when its file isn't written yet. So they become two questions:

- **`variable.exists`: is it there?** For "exists", "is there", "there is a file at %path%". A variable that was never set is a no; one that is there is asked itself. A path, a file, a folder and a url ask the disk or the server; every other value is there.
- **`variable.defined`: is the variable set?** For "is set", "is defined", "was given", "variable %x% exists". It's what `variable.exists` answers today, under its own name.

Both are actions that take the variable's name, so an `if` and an `assert` read the answer as they do for `file.exists`, and `not` stays where it is, in the `if`.

```csharp
// NEW on item: a value that is there exists. path has this member already; it becomes the override
public virtual Task<data<bool>> Exists(context context) => Task.FromResult(context.Ok<bool>(true));

// file, url and directory
public override Task<data<bool>> Exists(context context) => Path.Exists(context);
```

**Why not an operator** (what the plan said first, and Ingi said yes to): `if %never% exists` never reaches one. An action is stopped before it starts when a variable its options read was never set (`Missing` in `goal/step/action/this.cs`); `variable.exists` gets past because its option is a name. An operator would have needed a new member in the core saying which option may be missing, two operators in the registry, an answer for a literal nobody has read, and a rule against a `Right`. The action needs none of it.

- **`if` and `assert` ask one evaluator** (from `equal-and-empty`'s review): today `assert` asks the operator itself, past the condition module's `[Code] IEvaluator`, so a replaced one changes only `if`. The evaluator's three `Evaluate` methods differ only in the action they take; they become one that takes the operator and the two sides, and `assert` asks it too. A module's own interface, so nothing in the core.
- A variable that isn't there is a no, not an error: that is the question.
- The value is asked as it stands. A file isn't read to know. A file name kept as a text (`set %path% = 'a.txt'`, with no `as path`) is a text, and it's there: yes, as today. `if there is a file at %path%` asks the disk for it, since `file.exists` makes a path of a text (backlog; asked of Ingi).
- Once a file has been used, the variable holds what was in it, and that is there. So a file deleted after that still answers yes; `if 'a.txt' exists` asks the disk again.
- **A path outside the app's folder with no permission:** `exists` gives the refusal, whole, as `path.Exists` answers it: a check that couldn't be made is not a no. `if 'x' exists` and `if %path%` answer no today and aren't changed here (backlog).

**Nobody has to learn a syntax for it** (Ingi's worry: "it's a very thin line, and it's very close to knowing a very strict syntax"). For everything but a path, a file, a folder and a url the two answer the same. The teaching says what is asked, not which word to use: about the variable (set, defined, given), or about the thing itself (exists, is there, is on the disk). Words that could mean either, about a value that may be a path, mean the thing.

**Neither is an error when the variable was never set,** at the build or at a run; both answer no. The build can't know what a caller gives.

**The LLM.** "is set" moves from `variable.exists` to `variable.defined`, in the two descriptions and in the notes of `if`, `compare` and `assert.compare`. Measured before it's built, 10 each: `if %path% exists`, `if %x% does not exist`, `check if %cart% exists, write to %there%`, `assert %path% exists`, `if %x% is set`, `if variable %x% exists`, `if 'a.txt' exists`, and in words the teaching doesn't hold: `if there is a file at %path%`, `if %path% is there`, `if nobody gave %path%`. The hard one is `check if variable %x% exists`, the words of some 25 tests, which point at `exists` by name. A goal built before this keeps `variable.exists`, which answers the same for everything but a path, a file, a folder and a url; so it's built again when its goal is.

## The locked core

| Change | Ingi |
|---|---|
| a text opens a value before it writes it: behaviour, no new member | 335 of app-systems: `write out %file%` prints the content |
| a directory writes its path; `Listed` and its `Open` and `Value` go | yes, 2026-12-29: "the output … would always be the path of the folder", "it should show the path (from app root, so it starts with /) on write out" |
| `Exists` on `item`, with `path`, `file`, `url` and `directory` as overrides | yes, 2026-12-29: shown to him with its code, then "Okay, I agree" to keeping `exists` and `is set` apart, which it's for |
| ~~the operators `exists` and `notexists`~~ | he said yes; not added after all (decision 6) |
| the action `variable.defined` (a module's own, not in the core) | yes, 2026-12-29, through plang-orchestrator |

## What goes

| What | In its place |
|---|---|
| a directory's listing when it's written, saved or put into a text | its path; `list files in %dir%` |
| `Directory_WriteOut_EmitsFlatListingOfLocations_NotContents` and Cut3's claim | the same tests, turned around: the path, never the names or the contents |
| "is set", "is defined", "was given" in `variable.exists`'s description and in the notes of `if` and `assert` | `variable.defined` |

## The patterns it follows

| Pattern | Here |
|---|---|
| one question, one answer, on the element | "are you there": the value's own. "What does a text show": the value's write, opened first |
| the first asker loads it | the text opens the file when it writes it, never before |
| one door | `if` and `assert` ask one evaluator |

## Tests

Each is seen red first. The plang tests are in `start.goal`. C# has the edges:

| # | Part | Test | Expected |
|---|---|---|---|
| 1 | 1 | every type there is, in a text and through `write out`, unread and read | the same characters, all four |
| 2 | 1 | a file that is gone, one with no permission, in a text | its own error; the variable isn't left failed |
| 3 | 1 | the same file twice in one text | read once |
| 4 | 1 | a file marked with its variables filled in, in a text | filled in, once |
| 5 | 2 | a directory in every view, before and after it's listed | its path |
| 6 | 2 | a folder with a secret file name or a refused folder, written out | its path; nothing is listed |
| 7 | 3 | every type there is, asked `exists` | yes, but a path, a file, a url and a directory by what is there |
| 8 | 3 | a variable never set; a dict's field that isn't there; a field a schema has that wasn't sent | no, no, no |
| 9 | 3 | a file asked `exists` | not read |
| 10 | 3 | a path that's refused, asked `exists` | the refusal, not a no |
| 11 | 2 | a folder given to an option that takes a path; a folder saved to a `.plang` and read back; `if %dir%` when it's gone | its path; the folder; no |
| 12 | 1 | `%photo!path%`, before and after the image is used | its path, both |

A changed text in a prompt is a new question: the llm tests whose prompts hold a read file get their answers recorded again.

## Not in this branch

- What `!type` says of a value nobody has read.
- `the failure of a read stays on the variable` (`Held`, backlog).
- Saving to a file name with no extension (backlog).
