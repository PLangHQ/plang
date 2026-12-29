# equal-and-empty

Three parts on one branch: a plain `%` in a text, what "equal" and "empty" mean, and plang tests for the eight modules that have none. One review and one merge into runtime2, when all three are done.

**Status, 2026-12-29:** parts 1, 2A and 3 are done and green. In 2B every goal is built with `assert.compare` (1,151 asserts); the ten old actions are out, and the full gate is green. The review passed. What's left: its small things, docs, the last gate and the merge.

**The lighter way:** tests first, two hours a part, one review at the branch's end. What hangs on the LLM is measured before it's built. Security isn't needed, unless what C#'s `Equals` answers for two paths, or a path's hash, turns out to change (permission grants stand on them).

Traces to: the decisions in `../summary.md`, numbered there.

## Why

**A plain `%`.** `like '%apple%'` can't be written: plang reads `%apple%` as a variable, and the step stops because nobody set it. v0.1 has `\%` for this.

**Empty.** `if %quantity% is empty, write out "Fill in the quantity"` tells a person who typed 0 to fill it in. And `assert %hash% is not empty` passes when `%hash%` holds nothing at all, so a test can hide an error.

**Equal.** `assert %path% equals "/a.txt"` fails with "Expected /a.txt, Actual /a.txt". Two reads of the same picture are never equal. In C#, three methods answer the one question "are you equal to this?", and for a choice and a text they disagree.

**An assert says less than an `if`.** `assert %score% is at least 0` is built as "greater than 0", and nothing is said.

**Tests.** Browser, code, http, module, screen, terminal, timer and window have 32 actions and no plang test in a folder of their own.

## What the developer sees

### Part 1: `\%`

| Step | Today | After |
|---|---|---|
| `set %like% = "\%apple\%"` | reads a variable, stops | `%apple%`, seven characters |
| `set %like% = "\%%name%\%"` | stops | `%`, the name, `%` |
| `write out "100% sure"` | `100% sure` | the same; no `\` is needed |
| `write out "100\% sure"` | `100\% sure`, if the build gets past the `\%`, which JSON can't read | `100% sure` |
| `set %folder% = "C:\\%name%"` | `C:\` and the name | the same |
| `set %folder% = "C:\%name%"` | `C:\` and the name, if the build gets past it | `C:%name%`, no variable read |
| `read mail.txt, load vars, write to %mail%`, then `write out %mail%` | `Hi %name%`, as the file has it | `Hi Ada` |

The rule: right before a `%`, `\%` is a plain `%` and `\\` is a plain `\`. Everywhere else a `\` is what it is today (`\n` in double quotes is still a new line). The last row changes what a step says; no goal in `os/` or `test/` has a `\%`.

A `%` inside a value never needs a `\`: `%name%` holding `50%` is put in as it is.

### Part 2: equal and empty

| Step | Today | After |
|---|---|---|
| `if %quantity% is empty`, holding 0 or false | yes | no |
| `if %quantity%`, holding 0 | no | no, as today |
| `if %x% is empty`, holding "", no value, an empty list or dict, a folder with nothing in it | yes; a folder that exists: no | yes |
| `if %file% is empty`, a file of 0 bytes | a `.csv`: no; others yes | yes, whatever its format |
| `if %prices% is empty`, a `.csv` with only its header line | no | yes |
| `if %file% is empty`, `orders.json` holding `[]` | yes | yes |
| `if %x% is null` | only for no value | the same as `is empty` |
| `assert %x% is empty` | only for "" | the same as in an `if` |
| `if %path% equals "/orders/../orders/new.txt"` | an error | yes, when it's the same place |
| `if %photo% equals %other%`, the same bytes | no | yes |
| `if %path% contains "orders"`, `if %id% contains "-"` | no | yes, when the letters are in it |
| `assert %score% is at least 0`, `assert %name% starts with "A"`, `assert %x% is a number` | built as something else | what it says |

A variable that was never set stays an error in all of them (`never-set`).

### Part 3: tests

Nothing changes for the developer.

## How it works

### Part 1

Ingi, 2026-12-29, turning down a new `IsTemplate` on `item` and on the parser: "each type is responsible for itself". So nobody asks a value whether it must be filled in. Nothing is added to `item`, the parser or the Data; `HasVariable` means what it means today.

**`\%` is an escape, as `\n` is, and it's read where `\n` is read:** in formal's quoted text (`goal/step/action/formal/reader.cs`). `"\%apple\%"` is read as the text `%apple%`, with no variable and no template mark, and the `.pr` keeps it as that. A plain text is never searched for variables when it runs, so it stays what it is. A path, a list's row and a dict's value get it the same way, since each is read from such a text.

**A text that also holds a variable fills itself in, as today.** `"\%%name%\%"` is a template, so it stays as the step wrote it until it's used. Then the text itself puts the name in and takes the `\` away, in the same pass (`Rendered` in `type/item/text/this.cs`). That pass goes by position: today it finds a variable by its letters (`At`), so in `"\%name% %name%"` it would fill in both.

**Each of the others does its own part:**

- **a list or a dict** fills its rows one at a time, as today. A row that only has a `\%`, beside a row with a variable, is a text that fills itself (json's `Stamped` makes it a raw text today).
- **a file** read with its variables filled in stays a file until it's used. Then its text fills itself. That holds when it's written out too: today the file writes its bytes as they are and never looks at its mark (`Write` in `type/item/content/this.cs`), though a kept or sent one is filled in (`kept-values`). The file's own write does it, once; if the plang format has a way of its own for it, that one goes.
- **a `.json` file** is filled in before it's parsed, as raw characters, where json writes each `\` as two. So json's own source counts them as json does: `"\\%name%"` in the file is a plain `%name%`. Without that, the file's `"C:\\%name%"` would come out as broken json.
- **a dict's key** is never filled in, so it needs no `\`.

**What a `\` means there:** right before a `%`, `\%` is a plain `%` and `\\` is a plain `\`. A `\%` neither opens nor closes a variable, so `"20%off\%"` is `20%off%`. That is the parser's to say (`type/item/variable/parser/this.cs`, `Close`), for every one that reads a text for its variables.

**A text writes itself in formal so that it reads back as itself.** A plain text `%apple%` is written `"\%apple\%"`, or the reader would take it for a variable; one that holds a variable is written as the step wrote it. Today formal's writer doubles every `\` (`Quote`), which would turn a `\%` into a `\` and a variable.

**`Cover` reads the step's quoted texts as they're meant,** which `Meant` in the same file (`goal/step/this.Validate.cs`) does for one of its checks already. `Meant` asks formal's reader, not json's, so a step's text and an answer's are read by one rule. `Between` cuts a text by position, not by the variable's letters.

**A template from outside** has no variables here, as today, so nothing is put into it. Its `\%` is a `%`: whoever marked it a template wrote it as one.

**The LLM needs no new sentence.** Measured by the builder on 2026-12-29 with today's prompts: of 50 first answers, 48 copy the `\` as the step has it, 2 double it (both for a single-quoted text), none drop it. So `Cover` has to refuse a doubled one, as it does today in most places, also at the start of a text, where `"\\% off"` passes for `"\% off"`. Formal's reader is also asked before the writer is, when the build looks at what the step says already (`goal/step/pick/list`), and has to read `\%` there too.

### Part 2, step A: the values

**Each type compares itself in one place.** `Order` (what a step asks) and `Equals` (what .NET asks) both ask it. `Equals` can't ask `Order`, which may wait for a file or a setting and needs a context. As `number` has it already; for `datetime`:

```csharp
// NEW, private: the one place that compares two datetimes
private int CompareTo(@this other)
{
    return Value.ToUniversalTime().CompareTo(other.Value.ToUniversalTime());
}

// today's (type/item/datetime/this.cs:111), asking it
protected override ValueTask<Comparison> Order(item other, context context)
{
    var b = other as @this ?? Create(other, Type);
    if (b is null) return new(Comparison.Incomparable);
    var c = CompareTo(b);
    …
}

// .NET's: two of the same type, equal when the answer is 0
public override bool Equals(object? obj)
{
    return obj is @this other && CompareTo(other) == 0;
}
```

- `"5"` still equals 5 in a step: `Order` makes the text a number first. .NET's `Equals` takes only its own type, so a choice no longer says it equals a text that says it doesn't equal the choice.
- `list` and `dict` walk their rows, which may wait, so only `Order` answers for them. Neither has an `Equals` today, and neither gets one.
- `number` keeps its two: a step compares to a set number of digits, .NET exactly.
- A type's hash and its `Equals` agree, and a test asks it of every type that has an `Equals` of its own.
- **`item`'s own `Order`**, which today says equal only for the same object, also asks `Equals`. So a type that has an `Equals` and no `Order` (a path, a C# object, a variable) answers a step and .NET alike, with nothing of its own.
- A type with only an `Order` (list, dict, image, base64, a hash, a signature, a sensitive value, unread json) is, to .NET, the object it is. A step never asks .NET: a list finds, sorts and drops doubles through `Compare`.

**A path** gets an `Order`, ranked above text so it drives: it reads the text as a path, as a step's path is read, and asks its own `Equals`, which compares the places. It answers equal or not, never less or greater.

**An image** gets an `Order` by its bytes, which opens the ones that aren't read. It gets no `Equals`: a hash by the bytes would change when the image is read, and events bound on it, which are found by it, would be lost.

**`contains`** on a path and a guid asks the letters, as `starts with` does already (`Letters`).

**Empty is the value's own answer.** `is empty` asks the Data, which asks the value it holds:

```csharp
// NEW on data, beside ToBooleanAsync. A failure on the way is this Data's, as there
public async ValueTask<bool> IsEmpty()

// NEW on item: not empty. A type that can be empty says so itself
public virtual ValueTask<bool> IsEmpty(context context) => new(false);
```

| Type | Empty when |
|---|---|
| null | always |
| text, tag, prose, sensitive | no characters |
| list, dict | no rows, no entries |
| binary, base64, image | no bytes |
| table | no rows, with or without headers |
| code | no characters |
| directory | nothing in it |
| a parent, a snapshot, an archive, a thing's own properties | there is none, or nothing in it |
| file, url | no bytes, else what its content answers |
| everything else, number and bool among them | never |

**A file is read by its first asker, and the Data asks once:** what the value opens to, through `Held`, is asked whether it's empty. A file has no answer of its own. One of 0 bytes reads as nothing, or as an empty value of its type, in every format there is (a test goes over all 150 extensions). Only a `.pr` of 0 bytes doesn't: it's a broken program and gives its own error, as broken json does.

`isempty` and `isnotempty` in `data/Operator.cs` ask this in place of `Truth`. `Truth` stays for a condition with no operator. `where` and a schema's rules use the same operators, so they follow.

**`is null` is taught as `is empty`** in the condition module's tables. `Operator="=="` with `Right=null` still runs as today for whoever writes formal.

**Ten places compare somebody else's value by its text** (backlog, "The value answers its own equality"). The coder found them again on 2026-12-29, by what they do. One is changed here, since both sides are values and the value has the answer: `module/archive/type/archive/kind/this.cs:40`, which asks whether two paths are the same place. The others go to the backlog: they compare a value with a C# string, or (`goal/list/setting/this.cs:36`) with a list's row that may still be a text.

### Part 2, step B: one assert

`assert.compare(Left, Operator, Right, Message)` in place of the ten actions, with the operators `if` has. `Operator` may be left out, as in `if`: then it's Left's own truth. It asks `Operator.Evaluate` and `Operator.Operands`, as the condition module does, so the two can't answer differently. The failure shows both sides: `Expected: >= 0, Actual: -1`.

| Today | After |
|---|---|
| `equals`, `notEquals` | `==`, `!=` |
| the same, against "" for "is empty" | `isempty`, `isnotempty` |
| `greaterThan`, `lessThan` | `>`, `<` |
| `contains`, `notContains` | the same words; Left holds, Right is held |
| `isTrue`, `isFalse` | `==` true, `==` false |
| `isNull`, `isNotNull` | `isempty`, `isnotempty` |

**The price:** every goal with an assert is built anew, about 550 with 1,151 asserts. Ingi said yes to it on 2026-12-29, after the first 20 goals had shown what it costs: about $0.55 for the writer. Each assert's old and new `.pr` were held together by the table above, and one that wasn't what the table says was read by eye, so no test lost what it proved without anyone seeing it.

**An assert with no variable on either side is refused by the build,** whatever its operator, since it gives the same answer every run. `!=` between two kinds of value is an error, as in an `if`. An assert leaves a variable as an `if` with the same words leaves it.

### Part 3

One test at least for each action that can run without a screen or the network, in words, built by the builder, at `test/module/<name>/`.

| Module | Actions |
|---|---|
| terminal | start, send, wait, stop, open |
| timer | start, end, sleep |
| code | load, list, setDefault, remove |
| module | add, remove |
| http | request, download, upload |
| screen | open, listen, send, draw, close |
| window | open, navigate, call, post, screenshot, reload, close |
| browser | start, send, stop |

- **http** goes against a server on this machine, never one on the net: a small script beside the tests, started with the terminal module (decision 42).
- **screen:** open, send, draw and close. **Not tested here:** `screen.listen`, window and browser (decision 43), and `module.add` (decision 45).
- `test/module/http` has two files that don't run; they are made to run or go.
- A bug found on the way goes in the backlog, unless this branch caused it.

## The locked core

| Change | Ingi |
|---|---|
| the parser: `\%` opens no variable, and closes none | yes, for "`\%` for all of plang" |
| `text` writes itself in formal its own way (an override of `Write` for formal's writer; nothing new is called) | yes, Ingi 2026-12-29 (decision 28) |
| `IsEmpty` on `data` and on `item`, with the types that override it | 2026-12-29: "The data class itself should actually be able to answer this", "each type should know how to actually answer that question", "The table looks right" |
| `AreEqual` goes, from 12 types | yes, 2026-12-29 |
| `path` and `image` override what compares them | yes, 2026-12-29 |
| `path` and `guid` override `Contains` | the architect's, no new member; told to Ingi |
| `assert`'s ten actions become one | yes, 2026-12-26 |

Anything more comes to the architect first. The surface golden is re-pinned with this table as its reason.

## What goes

| When | What | In its place |
|---|---|---|
| part 1 | nothing | |
| 2A | `AreEqual` on binary, bool, choice, date, datetime, duration, guid, null, tag, time | `Order`, `Equals` |
| 2A | `dict.AreEqual`, which waits | `dict.Order` itself |
| 2A | the arms of `Equals` that take another type, a raw `string` or C#'s null (choice, path, number, kind, clr, null), where nobody needs them | `Order` |
| after `option-read` | `text.AreEqual`, with its last asker, `on error key=…` (`module/on/error.cs`) | `Equals` |
| 2B | the ten assert actions, their markdown, their methods on `IAssert`, and `Unvarying`'s words about `assert.equals` | `assert.compare` |
| 2B | "or in either order" in `assert.contains` (`IsHeld`) | Left holds Right |

**Stays:** `Compare`, `Rank`, `Order`, `ToBooleanAsync`, `Held`, `Operator.Truth`, `number`'s own `Equals`, `Unvarying` itself.

A row that looks wrong against the real callers comes back to the architect; it isn't kept in silence.

## The patterns it follows

| Pattern (`Documentation/v0.2/obp-patterns.md`) | Here |
|---|---|
| one question, one answer, on the element | "are you equal", "are you empty": the value's own, one place each |
| the value answers | the Data asks its value; no type is looked at from outside |
| the first asker loads it | a file and an image are read when asked |
| one door | `\%` is read where `\n` is read; a text with a variable takes it away as it fills itself in |
| each type is responsible for itself | nobody asks a value whether it must be filled in |
| a choice belongs on the element | assert and `if` use the same operators |

## Tests

Each is seen red before its change. The plang tests are in `start.goal`, in words, one for each row under "What the developer sees". C# has the edges:

| # | Part | Test | Expected |
|---|---|---|---|
| 1 | 1 | the parser: `\%a%`, `\\%a%`, `\\\%a%`, `\%` at the start and at the end | none, `%a%`, none, none |
| 2 | 1 | `"\%name% %name%"` | only the second is filled in |
| 3 | 1 | formal: a plain text `%apple%`, a plain text with a `\` right before a `%`, a template `\%%name%`, a new line and a `"`, written and read back | each reads back as itself; the plain `%apple%` stands as `\%apple\%` |
| 4 | 1 | `Cover` with a right answer to `"\%apple\%"`, and to `"C:\\%name%"` | no complaint |
| 5 | 1 | a path option, a list's row and a dict's value with `\%` | a plain `%` in each |
| 6 | 1 | a file read plainly that holds `\%`; the same file read with its variables filled in | as it is; `%` |
| 7 | 1 | a `.json` file that holds `"\\%name%"` and `"\\\\%name%"`, read with its variables filled in | a plain `%name%`; a `\` and the name |
| 7b | 1 | a text from another plang, marked a template, holding `100\% sure` and a variable | `100% sure`, and the variable is not filled in |
| 7c | 1 | `"20%off\%"` | `20%off%`, no variable |
| 7d | 1 | `Cover` with a right answer to `"\%name% %name%"`, `"100\% sure"` and `'\%apple\%'` | no complaint |
| 7e | 1 | the `.pr` of `set %like% = "\%apple\%"` | a plain text `%apple%`: no template mark, no variable list |
| 7f | 1 | the list `["\%b%", "%b%"]` | only the second is filled in |
| 7g | 1 | `Cover` with `"\\% off"` for the step's `"\% off"`, and `"\\%%name%\\%"` for `'\%%name%\%'` | refused: the answer doubles the `\` |
| 7h | 1 | the build of `set %like% = "\%apple\%"`, up to where the writer is asked | gets there; today it stops before |
| 8 | 2A | every type: is it empty, with nothing in it and with something | the table; a new type without a row fails |
| 9 | 2A | every type with an `Equals` of its own: two equal ones have the same hash, `Equals` answers the same both ways, and `Order` agrees for two of a type | holds |
| 10 | 2A | a file that can't be read, asked `is empty` | its own error, not "yes" |
| 11 | 2A | a path against a text that names another place, a text that is no path, a url in another case | not equal, never an error |
| 12 | 2A | two images, one not read yet: a step's `equals`, and .NET's | equal; not equal |
| 13 | 2B | each operator, once in an assert and once in an `if`, over the same values | the same answer |
| 14 | 2B | an assert with no variable on either side (`true`, `5 == 5`, `10 > 5`, `"" isempty`) | the build refuses it; one with a variable on either side builds |

The commit that changes teaching re-runs the decider's fixtures and the page goldens, as `CLAUDE.md` says.

## Not in this branch

- A `.csv` or `.html` file read with its variables filled in (backlog): it stops with an error.
- `path.RootComparison`, which is a static, and the sandbox's own compare of paths (backlog).
- The other calls of `ToString()` that make text to show it.
- The 39 plang tests switched off by their name (`*.test.goal2`).
- Moving other finished plans' tests into the concept tree.
- A file nobody has read, put into a text, gives its path (`"got: %c%"`). It's older than this branch, and goes in the next small one, with `%file% exists` (decision 61).
- What `!type` says of a value nobody has read, and a `create` moment for it (backlog).
- A plang test for `module.add` (decision 45), `screen.listen`, window and browser (43).
