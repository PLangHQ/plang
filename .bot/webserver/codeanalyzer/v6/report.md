# webserver, codeanalyzer v6: stage 2 run 2, 918a8baab..bcad7ca0c

**Verdict: NEEDS WORK (FAIL, the coder).** The builder's part is fine (`FromAGuard` checks what its comment says).

Findings are numbered by pattern (`obp-patterns.md`). Probes were a throwaway C# test on a real port, deleted; one
temporary edit of `event/on/after.cs`, reverted.

## Blocking

### 1. A redirect in an `after` event doesn't end the request's goal (pattern: the value answers)

`PLang/app/event/on/after.cs:37` keeps an event's answer only when it failed. A redirect answers a success that is a
return (`response/redirect.cs:22`), so its return is dropped and the page's goal goes on.

```
Page        - set %x% = 1            (or any step)
            - save "x" to 'after.txt'
bound       after set / after timer.sleep / after %x% on set, call Moves
Moves       - redirect to "/login"
```

Run: the client gets the 302, and `after.txt` **is saved**, in all three. A `before` event stops the goal as it should.
"After the user is loaded, check them, else redirect" is a plain way to write a guard, so what 103 closed is open here:
a delete or an order after that step is done. `AnswerTests.ARedirect_EndsTheRequestsGoal` has no after-moment in it.

**Fix direction, tried:** `if (!answer.Success || answer.Returned) result = answer;` stops all three. A `return` in the
event's own goal is spent when that goal is left, so it still passes on. Events are locked: this is a behaviour fix with
no new member. I ran only my probes with it, not the suites. Add the after cases to the test.

### 2. A reserved name, or too many fields, in the query answers 500 where the body answers 400 (one question, one answer)

`type/path/this.cs:48-58`: `Query`'s getter builds the field list, which throws `RequestUnreadable` 400. Read through
`%!user.data%` it is kept as `_refused` (`request/this.Data.cs:64`) and `Code()` gives the visitor its 400. Read through
`%!user.path.query%` nobody keeps it, so `Code()` calls it the app's own trouble.

Run, `?%40schema=1&from=2`: `%!user.data.from%` → **400**, `%!user.path.query.from%` → **500**. More than 1024 fields
goes the same way (by reading). Both paths have to know the refusal is the visitor's.

### 3. How an address is settled is written twice (one question, one answer)

`request/pattern/this.cs:64-71` splits, drops `""` and `.`, and joins, as `path/this.cs:125-136` does. They differ on
purpose about `..` only. A change to what counts as one name in `path` would leave a guard's pattern behind, and a guard
that misses is silent. The pattern should ask `path` for the names and keep its own refusal of `..`.

### 4. The bench: the root request is +70 KB over run 1, with no reason in the decisions

planghost, `webserver r4` against `webserver r3` (5f04d7b35; no code changed between it and 918a8baab). One round.

| Number | r3 | r4 | Band |
|---|---|---|---|
| Root request, KB | 3155 | **3225** | ±3 |
| Root birth, KB | 2050 | **2091** | ±25 (this branch has read 2040 to 2091) |
| Sub birth / sub request, KB | 35 / 180 | 35 / 178 | as before |
| Ms, all four | | | inside the band |
| Held, sub / root (MB, last after 300 s rest) | | 1.9 / 1.2 | flat, no leak |

Decision 97 explains run 1 (+29 KB). Run 2's growth needs telling by its parts (the new types `request`, `pattern`,
`ip`, `part`, `cookie.site` and the `response.cookie` action are my guess, not measured) and a row in the decisions.
This needs no code unless a part can go.

## For the architect (not blocking, no code asked)

- **Work on its own.** A redirect in `foreach … in parallel` or `call X in parallel` doesn't stop the page's goal (run:
  `after.txt` saved). By reading, a `wait for` wouldn't either: `loop/foreach.cs:147` answers a fresh `Ok`. Does 103
  mean these too? I'd say no, and the plan says so.
- `webserver/start.cs:46` is a second place that reads an action's `parallel` option by its name (the first:
  `event/call/this.cs:82`). One member on the action would answer both; it is an added member, so it is yours.
- `webserver/channel/this.cs:41-50` picks a value's format by its type. The value could answer it, with a new member on
  `item` (locked).
- `request/this.cs:228` `Cut(app)` walks every actor's tasks; it is `app.Settle`'s sibling and would sit there (an `app`
  member, locked).

## Nits, with the coder's next commit

- Names: `saved` is what the after events answered (`request/this.cs:177`), `told` a token registration (`:146`), `up`
  that the time is up (`:145`), `server` a context (`:105`); `_isOpen` is the step's `Http` (`cookie/this.cs:17`).

## Checked and clean

- The body is read by the first asker only (`Lazy`), within its size as it comes and as it unpacks.
- An answer's status, headers and cookies are held in `type/answer` alone; one rule for a header's and a cookie's name.
- One `path` judges an address for routes and patterns (but see 3).
- `on.cache` and `on.error`'s changes each have a case in the redirect test.
- Core additions: `error.Id` marked (105); `code`'s `Contains`, `Equals`, `GetHashCode`, `Order`, `Rank` overrides
  (104). No other added member on the locked core.
- What `write out` sends for `%!user.data%`, `.header%`, `.cookie%`, `.path.query%` (json) and `.path%`, `.ip%` (text).
- `on.cancel` with a step after it: already in the backlog, not raised.

Not run: `./dev.sh full` and `plang --test` (the coder's gate on b295ffe5f and the builder's 32 of 32 stand).
