# v8: what was done

## 1. A redirect in an event after a step

`event/on/after.cs` kept an event's answer only when it failed. It now keeps one that returns too:

```csharp
if (!answer.Success || answer.Returned) result = answer;
```

No new member. `ARedirect_EndsTheRequestsGoal` has 14 cases, four of them new: after a step's action, after a variable's set, after a goal the page calls, and after a step of the guard's. All four were red with the change taken out again.

One thing follows from it: `return … 2 levels up` in an event after a step now also leaves the goal the step is in, where it was dropped before. I read that in the code; there is no test of it. An event **before** a step still drops such a return, since only a cancel or a failure counts there.

## 2. A query that can't be read

The refusal was lost earlier than the review says. A member that throws is read by reflection, and `type/property/this.cs` let reflection wrap what was thrown. So the error became a new `WriteError`, and nobody could know it as the visitor's. `Write` in the same class already asks for no wrapping; `Read` does now too. It is inside the type system, a behaviour fix with no new member.

The path then keeps the one error it gives every asker (`Refused`), and the request asks it for the status. Both names answer 400, a second time and after a recovery too (`AQueryThatCantBeRead_IsA400_ByEitherName`).

## 3. One settling

The pattern is settled by `path`, through a constructor that takes a text (`new path.@this(text, type)`). The path's own comparison with a text uses the same one. The pattern keeps its refusal of `..`, `\` and a text that doesn't begin with `/`.

## 4. The bytes, by their parts

Measured on planghost with the bench's own program, each piece of run 2 added to `918a8baab` in turn. Each number is the middle of three rounds; 200 requests in each round, where the bench runs 3,000, so the totals are a little higher than the bench's. A few KB between two rows is noise.

| | Birth, KB | Request, KB |
|---|---|---|
| `918a8baab` | 2048 | 3200 |
| run 2 as reviewed | 2092 | 3270 |
| **now** | **2095** | **3237** |

| Part | Birth | Request |
|---|---|---|
| A nested setting given its defaults (`item/setting`) | 0 | +25 to 30 |
| `webserver.ip` | +15 to 20 | about the same |
| The `response.cookie` action and its `site` | +5 to 10 | under 5 |
| `part`, the query on `path`, `code`'s answers, `%error.id%`, the event clauses, the teaching files | 0 | 0 to 10 |
| `webserver.request` and `webserver.request.pattern` (what is left, not measured alone) | about 20 | about 20 |

**The first is gone.** It gave every nested setting its defaults, so `call.setting`, which every goal reads, had two more classes reflected in every root. It was there for one default, `request.size`. The request's setting now makes its 16 kb itself, and `item/setting` is as it was before run 2. A request with nothing set still may send 16 kb (`WithNothingSet_ARequestMaySend16Kb`).

**The rest is the birth's**, about 40 KB: a root reads each new type and action once.

**A row for the decisions, proposed:** *What run 2 cost a root app: about 40 KB at birth, and the same 40 KB in the bench's root request. It is three new item types (`webserver.ip`, `webserver.request`, `webserver.request.pattern`) and the `response.cookie` action, each read once at a root's birth. They stay: they are what a goal reads, binds and says. A sub app's birth and request are as they were.*

I wrote no bench row: 3,000 requests on the last commit are the codeanalyzer's to run.

## 5. The names

`saved` is `answer`, `told` is `registration`, `up` is `timeout`, `server` is `context`, and the cookie's `_isOpen` is `_http`, as its step says it.

## New names

`path.Refused` and a second constructor of `path`, both internal. `path`'s private `Refused()` is now `Unreadable()`.

## Smells checked

- *replace, never beside*: the pattern's own settling and the path's `Is(string[])` are gone.
- *fork*: none new.
- *no static*: none new.
- *clr leak*: the size's 16,000 bytes are written once, in its setting.

## For the architect

- **A `[Default]` on a setting inside a setting does nothing**, and says nothing: the member stays null. It was so before run 2 and is again. No such setting declares one today. In the backlog.
