# codeanalyzer v10: webserver stage 4 (files)

Range 0b8ccae2e..07f65271f, the runtime2 merge aside. **Verdict: NEEDS WORK. Next: coder.** The builder's part is fine.

## Fix before it goes on

### 1. A goal or a `.pr` with a `:` in its name is served (confirmed by a probe)

`PLang/app/module/webserver/type/route/static/this.cs`, `IsSent`: `var plain = name.Split(':')[0].TrimEnd('.', ' ')`.
The cut is there for Windows' `Start.goal::$DATA`. On Linux `:` is a character of a name, so what follows it is never
judged. Under `add static route "/**"`:

```
/a:b.goal   => 200 OK | SECRET goal words
/a%3Ab.goal => 200 OK | SECRET goal words
/x:y.pr     => 200 OK | SECRET pr words
/Plain.goal => 404
```

That breaks 112. A fix that keeps both: judge every part of `name.Split(':')`, each trimmed. `Start.goal::$DATA` is
still refused by its first part, `a:b.goal` by its second. Rows for `/a:b.goal` and `/x:y.pr` in `NeverSentTests`,
seen red first.

### 2. The request's time is not given back as it was

`PLang/app/module/webserver/type/request/this.cs`, `Send`:

```csharp
if (!isTimed) _time?.CancelAfter(System.Threading.Timeout.InfiniteTimeSpan);
var sent = await _answer.Send(make(_message), context, context.CancellationToken);
if (!isTimed) _time?.CancelAfter(_timeout);
```

- **A send that throws leaves no time at all** (read, not run). `answer.Send` rethrows (`FileChanged`, an I/O error),
  so the third line is skipped. With no `after request` event, `Run` goes to `Settle(app, time.Token)`, and that token
  now never cancels: what a guard started on its own is never cut, and the request's app stays until the server stops.
- **It doesn't stand still, it starts over.** `CancelAfter(_timeout)` gives the whole time again, whatever the guard
  had used. The class comment and `result.md` say it stands still.
- **No test holds the third line.** `AFileThatTakesLongerThanTheTimeout_IsSentWhole` has a guard with nothing left
  running, so it would pass with the line deleted (read).

**The architect's second question: yes, the time has an owner.** `_time`, `_timeout`, `_clock` and the three
`CancelAfter` calls are one thing: a request's time, which is held, let go and runs out. Its own type (`request/time`)
with a hold that is disposable:

```csharp
using (_time?.Stand())            // keeps what is left, gives it back however the send ends
    return await _answer.Send(…);
```

`Send` then has no `if` around the timer. Tests: a guard's parallel work is cut after a send that throws, and it gets
what was left, not the whole time.

### 3. `_cache == null` is two kinds of one thing (the architect's first question: yes)

`PLang/app/module/webserver/type/file/this.cs` asks "which caller is this" in five places:

| Place | Static route's file | A file a goal writes out |
|---|---|---|
| `isAsked` | part and 304 even for text | part only if not text |
| the `Cache-Control` block | cache, `Vary`, tag, time, 304 | none |
| `Content-Length` | said | not said |
| `isEnd:` | ends the answer | more may follow |
| `If-Range` in `Range()` | compared with the tag | never a part |

`isTimed` is the same bit a second time (**stored twice**): `_cache == null` exactly when `isTimed: true`, and the two
are passed by hand from the same two callers. Smells: **fork**, **stored twice**. Pattern: a type per kind, decided at
birth.

Shape: `type/file` is what both share (the range, the tag, the opening, the bytes) and is what a goal writes out. The
static route's file is a kind of it, born by `route/static` with its cache words, saying virtually: whether it is
asked for a part, its cache headers and 304, whether it ends the answer, and whether the time stands for it.
`request.Send(file, context)` then takes no flag. It costs no allocation per request beyond the one file there is now.

### 4. Getting a file ready to send is written twice, and the two differ

"One place sends a file" holds for the sending (`type/file` → `answer.Send`). What comes before it does not:

- `channel/this.cs`, `Send`: `Authorize` → refused or `Exits` → `path.Stat(context)` → `IsFile` → `new file(…)`
- `route/static/this.cs`, `Send`: `Authorize` → refused or `Exits` → `place.Stat(context)` → `IsFile` → `new file(…)`

The channel stats the **asked path** (the gate is asked again), and opens the place the first ask allowed. Static
stats and opens that one place. One birth on `type/file` (the path and the context in, the file or the refusal out),
with each caller keeping its own way of telling the refusal. Comes with 3. In the same lines, `return stat` when
`Value()` is null answers the write with a success and sends nothing.

## The named checks

- **Does each route answer for itself?** Yes. `route.Start` is abstract; neither the list nor the server asks a kind.
  `add.cs` asks the address whether it `HasStar`, which is the address's own answer.
- **Is a file's name judged in one place?** Yes, `IsSent`. It is wrong for `:` (1).
- **Does one place send a file?** The sending, yes; the getting ready, no (4).
- **Locked core:** no public member added. `action.IsParallel` is internal and was asked for by the brief.

## Smaller, fix with the above (boy scout)

- **A header is looked up by name in three places:** `file.Asked`, `file.Part`'s `Content-Encoding` check,
  `request/this.Data.cs:155`. A visitor's header is the message's to answer (`message.Header(name)`).
- **Creative names** in `type/file`: `says` / `said` are a header list and a header, `found` is the `stat`.
- **Opened box** in `IsSent`: `at.Absolute.Length > root.Absolute.Length`, twice. Ask the path whether it is still
  under the root.

## For the architect, not this stage's to fix

- **`channel/this.cs` reads the value's kind** (`Peek() is file { IsLoaded: false … }`, `Kind(types) is not plang`):
  **broken seal**. The way out is a virtual on `item`, which is locked. `channel.Kind()` and `image.Encode` also both
  ask "a text or a secret, in one of my formats". Both for `obp-cleanup.md`.
- **"Is this xml / characters" is answered twice:** `answer/content.IsText` and `Fluid.Encoder`, with different lists.
  It belongs on the kind (locked).
- **For security** (read, not run): a guard that only sets status 403 and returns still has the whole file sent, with
  that status. A goal route behaves the same. The guard tests cover redirect, throw and cancel.

## OBP smells over the stage's files

Hit: fork (3), stored twice (3, `isTimed`), second answer (xml), broken seal (channel), creative name, opened box,
stray helper (header lookup). Not hit: glued name, naked collection (the header list is older, from stage 1),
middleman, cross-file lock, split lifecycle, flat copy, raw hand-off, clr leak, late stamp (`_time` is set in `Run`,
and goes into its type with 2), envelope, eager placement, verb+noun.

`Fluid.cs`, `image/this.cs`, `event/call`, `goal/step/action`, `Kestrel.cs`: the stage's changes are clean.

## Builder

The two tests say what the brief ruled, the seven `.pr` files are in, `Cache="365d"`. The `on.cache` sentence has its
pin re-made. No finding.

## Bench (planghost, i5-11300H, 8 cpus; one run each, tiered PGO off)

| | r4 `bcad7ca0c` | v9 `f7459d58c` | merge `70c4f4741` | stage `07f65271f` |
|---|---|---|---|---|
| Sub birth, KB | 35 | 35 | 35 | 35 |
| Root birth, KB | 2,091 | 2,095 | 2,206 | 2,212 |
| Sub request, KB | 178 | 180 | 180 | 180 |
| Root request, KB | 3,225 | 3,207 | 3,321 | 3,335 |
| Held MB, root | 2.1, rest 1.9 | 2.1 | 2.1 | 2.1, rest 2.0 |
| Held MB, sub | 2.0, rest 1.2 | 2.0 | 2.1 | 2.1, rest 1.2 |

- **Held memory is flat**, with its rests. Times are inside their bands.
- **The stage:** root request +14 KB (band ±3), root birth +6 (inside). My inference is the stage's new classes, which
  a root app's scan pays for, as record.md has seen before; not measured part by part. Not blocking; wants its line in
  the branch's decisions.
- **The merge:** root birth +111 KB and root request +114 KB over v9. That is runtime2's, outside this stage, and far
  outside the band. **Architect:** it needs a reason or a look on runtime2.

## Tests run

`ProbeTests` (mine, removed) for finding 1. No full run: the coder's gate on `a9db37463` stands. I ran no mutations;
rows 53-57 and 69-72 were broken by the coder.
