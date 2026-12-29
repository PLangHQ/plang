# file-in-text

Three small things about a file and a folder: what they show inside a text, what a folder shows anywhere, and what `exists` asks.

**Status, 2026-12-29, 19:30:** started, from runtime2 8b03d0c29. Ingi has said yes to all three parts. First, at the same time: the tests, seen red; the coder's trace of parts 1 and 3; the builder's count of the words in part 3.

**The lighter way:** tests first, one review at the end, two hours. Security isn't needed: everything goes through the path's own permission check, as today. If part 3 changes what a refused path answers, that is a decision and not a side effect (see there).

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
| the file can't be read | `got: /a.txt` | the step stops with the file's own error |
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
| `list files in %dir%` | the names | the same |
| `if %dir% contains "a.txt"`, `if %dir% is empty` | ask what is in it | the same |

The path is from the app's root, so it starts with `/` (Ingi).

### Part 3: `exists`

| Step | Today | After |
|---|---|---|
| `if %path% exists`, the file is on the disk | yes | yes |
| the same, the file is gone | **yes** | no |
| `if %file% exists`, a file that was read but not used, now gone | yes | no |
| `if %url% exists` | yes | asks the server (HEAD), as `if %url%` does |
| `if %order% exists`, holding a dict, 0, "" or nothing | yes | yes |
| `if %order% exists`, never set | no | no |
| `if %path% is set`, `if variable %path% exists` | yes | yes, whatever is on the disk |
| `if 'a.txt' exists` | asks the disk | the same |
| `assert %path% exists` | asks the variable | the same as in an `if` |

## How it works

### Part 1

`Rendered` in `type/item/text/this.cs` writes each variable with `bound.Output(w)` and nothing before it. The channel and the Out view open a value before they write it (`item.Open`). The text does the same, in the same place, once for each variable. A value that can't be opened stops the render with its own error, as one that can't be read does today.

`Open` is there for every value already (content, image, an unread literal). Nothing is added.

**To trace first:** what else fills a text without going through `Rendered` (a screen's template, a `.csv` or `.html` read with its variables filled in, a dict or a list with an unread file in a row, `join`), and whether each shows the content. What doesn't is brought to the architect with the list, not fixed on the way.

### Part 2

A directory writes its path and opens nothing. So `Listed`, its own `Open` and its `Value` go, unless something else needs them; `List(context)` stays, and `contains` and `is empty` ask it. What it has listed is kept or not as today. By reading, `foreach %dir%` gives the folder itself once, not its files (`EnumerateItems` in `data/this.cs`); that is as it is today and isn't changed here.

### Part 3

Today `exists` and `is set` are built as one action, `variable.exists`. If that action asked the disk, `if %path% is set` would say no for a missing file. And `if %output% is not set, set %output% = 'result.txt'` would throw away the path a caller chose, when its file isn't written yet. So they become two questions:

- **`variable.exists`: is the variable there?** For "is set", "is defined", "variable %x% exists". It doesn't change.
- **`exists`, an operator beside `isempty`,** with `notexists`: Left alone, and the value answers. It works in an `if` and an `assert` at once.

```csharp
// NEW in Operator's registry, beside isempty
["exists"] = (l, _, c) => Exists(l, c),
["notexists"] = Negated((l, _, c) => Exists(l, c)),

// NEW on item: a value that is there exists. path has this member already; it becomes the override
public virtual Task<data<bool>> Exists(context context) => Task.FromResult(context.Ok<bool>(true));

// file, url and directory
public override Task<data<bool>> Exists(context context) => Path.Exists(context);
```

- **`if` and `assert` ask one evaluator** (from `equal-and-empty`'s review): today `assert` asks the operator itself, past the condition module's `[Code] IEvaluator`, so a replaced one changes only `if`. The evaluator's three `Evaluate` methods differ only in the action they take; they become one that takes the operator and the two sides, and `assert` asks it too. A module's own interface, so nothing in the core.
- A variable that isn't there is a no, not an error: that is the question.
- The value is asked as it stands. A file isn't read to know. A literal not read yet (`"/a.txt" as path`) answers for the path it is.
- Once a file has been used, the variable holds what was in it, and that is there. So a file deleted after that still answers yes; `if 'a.txt' exists` asks the disk again.
- **A path outside the app's folder with no permission:** `path.Exists` answers the refusal, and `if 'x' exists` answers no today. The two ways of saying it must answer alike. The coder shows both, the architect decides.

**Nobody has to learn a syntax for it** (Ingi's worry: "it's a very thin line, and it's very close to knowing a very strict syntax"). For everything but a path, a file, a folder and a url the two answer the same. The teaching says what is asked, not which word to use: about the variable (set, defined, given), or about the thing itself (exists, is there, is on the disk). Words that could mean either, about a value that may be a path, mean the thing.

**Neither is an error when the variable was never set,** at the build or at a run; both answer no. The build can't know what a caller gives.

**The LLM.** `%x% exists` moves from `variable.exists` to the operator, in the tables of `if`, `elseif`, `compare` and `assert.compare`; the line about a variable that is set keeps the other words. Measured before it's built, 10 each: `if %path% exists`, `if %x% does not exist`, `check if %cart% exists, write to %there%`, `assert %path% exists`, `if %x% is set`, `if variable %x% exists`, `if 'a.txt' exists`, and in words the teaching doesn't hold: `if there is a file at %path%`, `if %path% is there`, `if nobody gave %path%`. Built goals with a bare `%x% exists` are found and built again (some five).

## The locked core

| Change | Ingi |
|---|---|
| a text opens a value before it writes it: behaviour, no new member | 335 of app-systems: `write out %file%` prints the content |
| a directory writes its path; `Listed` and its `Open` and `Value` go | yes, 2026-12-29: "the output … would always be the path of the folder", "it should show the path (from app root, so it starts with /) on write out" |
| `Exists` on `item`, with `path`, `file`, `url` and `directory` as overrides | yes, 2026-12-29: shown to him with its code, then "Okay, I agree" to keeping `exists` and `is set` apart, which it's for |
| the operators `exists` and `notexists` | the same yes |

## What goes

| What | In its place |
|---|---|
| a directory's listing when it's written, saved or put into a text | its path; `list files in %dir%` |
| `Directory_WriteOut_EmitsFlatListingOfLocations_NotContents` and Cut3's claim | the same tests, turned around: the path, never the names or the contents |
| "it exists" in `variable.exists`'s description and in the notes of `if` and `assert` | `Operator="exists"` |

## The patterns it follows

| Pattern | Here |
|---|---|
| one question, one answer, on the element | "are you there": the value's own. "What does a text show": the value's write, opened first |
| the first asker loads it | the text opens the file when it writes it, never before |
| one door | `if` and `assert` ask one operator |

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
| 10 | 3 | `exists` with a `Right`; an assert `exists` with no variable | refused by the build, both |

A changed text in a prompt is a new question: the llm tests whose prompts hold a read file get their answers recorded again.

## Not in this branch

- What `!type` says of a value nobody has read.
- `the failure of a read stays on the variable` (`Held`, backlog).
- Saving to a file name with no extension (backlog).
