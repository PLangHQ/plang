# codeanalyzer v11: webserver stage 4, round 2

Judged 036c9c614 (code: fa6d3453f). Range 0b8ccae2e to the tip, the runtime2 merge aside; this round reads what changed
since v10 (07f65271f) and the files it touched. **Verdict: PASS, with a small list. Next: tester.** Nothing for the
builder (builder v6 is the newest; its two tests were judged in v10).

## v10's findings

| v10 | Now |
|---|---|
| 1. a `:` in a name served a goal or a .pr | Closed. `route/static/file.IsGoal` judges each part; rows in `NeverSentTests`. |
| 2. the request's time not given back | Closed. `request/time`, a hold let go however the send ends; `Send` has no timer `if` of its own. |
| 3. two kinds in one type | Closed. `route/static/file` is a kind; nothing asks whether a cache is null, `isTimed` is gone. |
| 4. a file made ready in two places | Closed. `file.Found()`; both callers hand `request.Send` a file. |
| smaller | Header lookup is `header.list`; `says`, `said`, `found` gone; `IsSent` asks `IsUnder`. |

## The files

`type/file`, `type/route/static/file`, `type/route/static`, `type/request/time`, `type/header/list`, `type/request`
(both halves), `type/answer`, `type/message`, `channel`, `code/Kestrel`: **CLEAN** but for the list below.

- One place sends a file: yes, and one place makes it ready.
- Each route answers for itself: yes. The list and the server ask no kind.
- A file's name is judged in one place: yes. An 8.3 short name (`ENV~1` for `.env`) is not a way round it: the path's
  resolve writes each part as the OS holds it long (`path/file/filesystem/this.cs:122`, read, not run).
- The Kestrel message's header list is made once per `Message`, and there is one `Message` per request.
- Locked core: nothing added or changed. `message.Header` and `header.list` are the module's own.

OBP smells over the round's files (fork, second answer, stored twice, flat copy, stray helper, broken seal, late
stamp, envelope, eager placement, verb+noun, glued and creative names): no new hit. `_time` set in `Run` is the one the
coder named; it is null exactly when no app is made.

## Small, for the next stage's coder

1. **`answer.Cut(status, text)` aborts an answer that has already ended** (`type/answer/this.cs`, read, not run):
   `if (_kind != null) Cut();` doesn't look at `_ended`. A static file that is all sent, with the request's time running
   out before `running` returns, gets `_connection.Abort()`, which can drop bytes still on their way. The window is
   tiny (a guard has to leave almost nothing), and it is stage 2's line. A fix has to keep what the line is for: a write
   that stands still is still let go.
2. **`request` has two `Send`s** that mean different things: `Send(file, context)` sends a file, the private
   `Send(user)` (`this.Data.cs:18`, older than this stage) gives the caller what the visitor sent.

Still open from v10, not the coder's: the broken seal in `channel/this.cs` and the two "is this characters" answers
(locked core, for `obp-cleanup.md`); for security, a guard that only sets 403 still has the file sent with that status.

## Bench (planghost, i5-11300H, 8 cpus; one run, tiered PGO off, load 2.96)

| | merge `70c4f4741` | v10 `07f65271f` | now `036c9c614` | lowest on record |
|---|---|---|---|---|
| Sub birth, KB | 35 | 35 | 35 | 35 |
| Root birth, KB | 2,206 | 2,212 | 2,214 | 2,040 |
| Sub request, KB | 180 | 180 | 180 | 178 |
| Root request, KB | 3,321 | 3,335 | 3,321 | 3,126 |
| Held MB, root / sub | 2.1 / 2.1 | 2.1 / 2.1 | 2.1 / 2.1 | flat |

Against the merge the stage now costs nothing on a request and 8 KB at a root birth (band ±25). v10's +14 KB on the root
request is gone. The growth up to the merge is stages 1-2 (decision 97) and runtime2's (flagged in v10, still the
architect's). No rests this run: the round touches neither the store nor its pool; v10 ran them.

## Tests run

`./dev.sh build`, then NeverSent, FileEvent, FileSent, StaticRoute, Answer, Out, Incoming, Error and Caller tests: no
failures. No full run (the coder's gate on `fa6d3453f` stands). No mutations: the coder saw the five new cases red.
