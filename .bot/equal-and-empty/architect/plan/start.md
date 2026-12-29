# equal-and-empty

Three parts on one branch: a plain `%` in a text, what "equal" and "empty" mean, and plang tests for the eight modules that have none. One review and one merge into runtime2, when all three are done.

**Status:** plan written 2026-12-29 on runtime2 5d970927a. Part 1 is started, on Ingi's yes the same day. The next part starts when the one before it is green.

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

The rule: right before a `%`, `\%` is a plain `%` and `\\` is a plain `\`. Everywhere else a `\` is what it is today (`\n` in double quotes is still a new line). The last row changes what a step says; no goal in `os/` or `test/` has a `\%`.

A `%` inside a value never needs a `\`: `%name%` holding `50%` is put in as it is.

### Part 2: equal and empty

| Step | Today | After |
|---|---|---|
| `if %quantity% is empty`, holding 0 or false | yes | no |
| `if %quantity%`, holding 0 | no | no, as today |
| `if %x% is empty`, holding "", no value, an empty list or dict, a folder with nothing in it | yes; a folder that exists: no | yes |
| `if %file% is empty`, a file of 0 bytes | a `.json` fails, others yes | yes, whatever its format |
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

**The parser says what opens a variable**, as today (`type/item/variable/parser/this.cs`, `Close`): a `%` with an odd number of `\` right before it opens none.

**The text is kept as the step wrote it**, in the `.pr` too. The one place that fills in a text's variables (`Rendered` in `type/item/text/this.cs`) also takes the `\` away. Today it finds a variable by comparing letters (`At`), so in `"\%name% %name%"` it would fill in the first one too: it has to skip a `%` that opens nothing.

**A text with a `\` before a `%` is a template**, though it holds no variable, since only a template is rendered. Today the build marks it by "holds a variable" (`Born` in `goal/step/action/formal/reader.cs`). A file read plainly has no mark, so it never loses a `\`.

**"Must be filled in" is a question of its own.** Today plang asks a value whether it holds a variable (`HasVariable`) and fills in the ones that do, so nobody would touch `"\%apple\%"`. That question can't be widened, since `read`, `save` and others skip their build check by it. Two internal members, one word (the coder's trace, 2026-12-29; **they wait for Ingi's yes**):

- the parser's `IsTemplate`: a variable opens in the text, or a `\` stands right before a `%`. The build marks by it.
- the value's `IsTemplate`: by default whether it holds a variable; text, source, list and dict say it themselves. `Data.Settle`, the view's writes and its variable list, a source's text and a json slot ask it in place of `HasVariable`.

The mark on the type can't answer it: a file marked for filling in is filled when it's read, not before, and a value from another plang can arrive marked. Such a value is not a template here: only the build's own bytes, and a file or url read with its variables filled in, are. So nothing from outside loses a `\`.

A row in the `.pr` that is a template with no variable writes `"variable": []`, since one with no list is refused as an old `.pr`.

**`\%` doesn't close a variable either:** `"20%off\%"` is `20%off%`.

**A `.json` file read with its variables filled in** is filled in before it's parsed, as raw characters, where json writes each `\` as two. So json's own source counts them as json does: `"\\%name%"` in the file is `\%name%` in the text, a plain `%name%`. Without that, the file's `"C:\\%name%"` would come out as broken json.

**A dict's key is never filled in,** so it needs no `\` and keeps one it's given.

**Formal keeps the `\` right before a `%` as the step wrote them, one or many.** Today it quotes a text as JSON does (`Quote` in `goal/step/action/formal/writer.cs`) and reads it back as JSON. That goes wrong in three ways:

- Written, `\%apple\%` becomes `"\\%apple\\%"`. `Cover` (`goal/step/this.Validate.cs`) reads the answer for its variables, finds one that isn't in the step, and refuses a right answer.
- Read, the `\%` an LLM copies from the step isn't JSON at all.
- Read as JSON, `"C:\\%name%"` becomes `C:\%name%`, and then nobody can tell it from a step that wrote `\%`.

So the `\` right before a `%` are neither doubled nor halved in formal; they are resolved in the one place above. JSON's other escapes are as they were. `Meant`, in the same file as `Cover`, reads the step's own quoted text as JSON; it asks formal's reader instead, so the two can't differ. The `.pr` is plain JSON, as today.

**The LLM is told once,** in the kernel (`os/system/builder/llm/Properties.llm`): copy `\%` as the step writes it. The builder first measures how often it comes out right without the sentence; if it does, no sentence is added.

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
- A type's hash and its `Equals` agree, and a test asks it of every type.

**A path** gets an `Order`, ranked above text so it drives: it reads the text as a path, as a step's path is read, and asks its own `Equals`, which compares the places. It answers equal or not, never less or greater.

**An image** gets an `Order` by its bytes, which opens the ones that aren't read. Its `Equals` and hash go by the bytes too; .NET can't wait, so there an image that isn't read yet equals only itself.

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
| binary, base64 | no bytes |
| directory | nothing in it |
| file, url | no bytes, else what its content answers |
| everything else, number and bool among them | never |

A file is read by its first asker. Its bytes are asked before its content is decoded, since a `.json` of 0 bytes can't be decoded; today `Held` decodes first. How the Data gets to ask the file first is settled between the coder and the architect before it's built.

`isempty` and `isnotempty` in `data/Operator.cs` ask this in place of `Truth`. `Truth` stays for a condition with no operator. `where` and a schema's rules use the same operators, so they follow.

**`is null` is taught as `is empty`** in the condition module's tables. `Operator="=="` with `Right=null` still runs as today for whoever writes formal.

**Ten places compare somebody else's value by its text** (backlog, "The value answers its own equality"). The coder finds them again by what they do, since the line numbers there are old, and asks the value instead: `goal/list/setting/this.cs:36` (two choices compared by `ToString`) is one.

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

**The price: 495 goals are built anew**, with 1,020 asserts. That is the one thing here that costs money and time, so:

1. **It waits for `option-read`**, which changes how every option is read. If that isn't merged by then, part 3 goes first.
2. The builder builds 20 goals and says what they cost in time and money. The architect tells Ingi the price for all of them before the rest is built.
3. Every assert's old and new `.pr` are held together by the table above, by a script that isn't kept. One that isn't what the table says is read by a person's eye. So no test loses what it proved without anyone seeing it.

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

- **http** goes against a server on this machine, never one on the net. What a plang test can start for it is settled first.
- **screen, window, browser:** first see what their C# tests stand on. This container has a virtual screen (Xvfb) and no Chromium outside plang's own. An action that can't run here is written down as such, not given a test that proves nothing.
- `test/module/http` has two files that don't run; they are made to run or go.
- A bug found on the way goes in the backlog, unless this branch caused it.

## The locked core

| Change | Ingi |
|---|---|
| the parser: `\%` opens no variable, and closes none | yes, for "`\%` for all of plang" |
| `IsTemplate` on the parser and on `item`, both internal | **open, asked 2026-12-29.** Not built before his yes |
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
| 2A | the arms of `Equals` that take another type or a raw `string` (choice, path), where nobody needs them | `Order` |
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
| one door | the `\` is taken away where variables are filled in, nowhere else |
| a choice belongs on the element | assert and `if` use the same operators |

## Tests

Each is seen red before its change. The plang tests are in `start.goal`, in words, one for each row under "What the developer sees". C# has the edges:

| # | Part | Test | Expected |
|---|---|---|---|
| 1 | 1 | the parser: `\%a%`, `\\%a%`, `\\\%a%`, `\%` at the start and at the end | none, `%a%`, none, none |
| 2 | 1 | `"\%name% %name%"` | only the second is filled in |
| 3 | 1 | formal: a text with `\%`, `\\%name%`, a new line, a `\` elsewhere and a `"`, written and read back | the same text; `\%` and `\\%` stand in formal as in the step |
| 4 | 1 | `Cover` with a right answer to `"\%apple\%"`, and to `"C:\\%name%"` | no complaint |
| 5 | 1 | a path option, a list's row and a dict's value with `\%` | a plain `%` in each |
| 6 | 1 | a file read plainly that holds `\%`; the same file read with its variables filled in | as it is; `%` |
| 7 | 1 | a `.json` file that holds `"\\%name%"` and `"\\\\%name%"`, read with its variables filled in | a plain `%name%`; a `\` and the name |
| 7b | 1 | a value from another plang, marked a template and holding `\%` | kept as it came |
| 7c | 1 | `"20%off\%"` | `20%off%`, no variable |
| 7d | 1 | `Cover` with `"\%name% %name%"` | cut at the second one, no complaint |
| 8 | 2A | every type: is it empty, with nothing in it and with something | the table; a new type without a row fails |
| 9 | 2A | every type: two equal ones have the same hash, `Equals` answers the same both ways, and `Order` agrees for two of a type | holds |
| 10 | 2A | a file that can't be read, asked `is empty` | its own error, not "yes" |
| 11 | 2A | a path against a text that names another place, a text that is no path, a url in another case | not equal, never an error |
| 12 | 2A | two images, one not read yet: a step's `equals`, and .NET's | equal; not equal |
| 13 | 2B | each operator, once in an assert and once in an `if`, over the same values | the same answer |
| 14 | 2B | an assert of a value written in the step | the build refuses it, as today |

The commit that changes teaching re-runs the decider's fixtures and the page goldens, as `CLAUDE.md` says.

## Not in this branch

- `path.RootComparison`, which is a static, and the sandbox's own compare of paths (backlog).
- The other calls of `ToString()` that make text to show it.
- The 39 plang tests switched off by their name (`*.test.goal2`).
- Moving finished plans' tests into the concept tree.
