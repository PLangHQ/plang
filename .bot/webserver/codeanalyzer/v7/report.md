# webserver, codeanalyzer v7: stage 2 run 2, the fixes after v6 (bca48c96f..e43450d3e)

**Verdict: NEEDS WORK (FAIL, the coder).** Nothing for the builder. v6 read the run up to `bcad7ca0c`; this reads what
came after. Probes were a throwaway C# test on a real port (deleted), and two temporary edits of
`event/on/after.cs` (reverted).

## Blocking

### 1. A failed step's error is lost when an event after it redirects or returns out (pattern: one question, one answer)

`PLang/app/event/on/after.cs:37`, `if (!answer.Success || answer.Returned) result = answer;`. **The line is the one I
proposed in v6**, and I tried it then only on steps that succeed. When `result` is a failure, a returning answer (a
success) replaces it, and nobody is told.

```
Page     - read nothing.txt          (fails)
bound    after file.read, call Two
Two      - return 1, 2 levels up
```

| Step fails, after event… | Line before the fix | Now |
|---|---|---|
| returns 2 levels | 500 with its number, error on the `error` channel | **200, empty, nothing on the channel** |
| redirects (`throw`, or a missing file) | 302, error on the channel | 302, **nothing on the channel** |

A guard written "after the user is loaded, redirect if …" now hides a load that broke.

**Fix, tried:** tell the channel before the failure is replaced.

```csharp
if (answer.Returned && !result.Success) await context.Actor!.Channel.Report(result);
if (!answer.Success || answer.Returned) result = answer;
```

With it all four probes report the error, the redirect still ends the goal, a step with `on error ignore` reports
nothing, and `AnswerTests` is 106 of 106. Add a failed step to `ARedirect_EndsTheRequestsGoal`'s cases, asserting the
channel got it. No new member.

Whether a returning answer should handle the failure at all, or the failure should stand, is the architect's to say
if they see it otherwise. Keeping the failure (`&& result.Success`) may not be enough by itself: by reading,
`on error ignore` would then let the goal go on past a redirect. Not tried.

### 2. Two parts that can't be read: the first one's error answers 500 (pattern: a birth fact, not a search)

`type/request/this.Data.cs:64,68` keeps **the last** refusal in one field; `type/request/this.cs:249` knows the
visitor's error by comparing references with it and with `path.Refused`. Each part caches its own error.

```
- set %a% = %!user.data.x%,   on error ignore      (bad json)
- set %b% = %!user.cookie.x%, on error ignore      (Cookie: @schema=1)
- write out %!user.data.x%                          -> 500, should be 400
```

Run: **500**. It takes a goal that ignores both, so it is narrow, but it is the second time this comparison misses one
(v6's was the query).

**Fix direction, not tried:** the refusal is born what it is. A module-owned subclass of `error` for "what the visitor
sent can't be read", made by `field.list`, `request` and `path`; `Code` asks `error is …`. Both `_refused` fields,
`path.Refused` and the `Interlocked` go. No core member.

## For the architect (no code)

- **Bench**, planghost, `e43450d3e`, one round: root birth 2098 KB, root request **3212 KB** (v6 3225, r3 3155, band
  ±3); sub 35 / 178 KB; ms inside the band. Held memory not rested again: nothing in these fixes holds anything (v6:
  1.9 / 1.2 MB, flat). The +57 KB over r3 is told by its parts in `coder/v8/result.md` (mostly the birth's three types
  and an action); **the decisions row it proposes isn't written yet**, and the number is explained only once it is.

## v6's findings

1. Redirect in an after event: closed, but see 1 above.
2. Query refusal 500: closed (tested by both names, a second ask too).
3. Settling written twice: closed, the pattern asks `path`.
4. +70 KB: about 30 gone, the rest told; the row above.

## Checked and clean

- `type/property/this.cs`: a member's throw comes out unwrapped. Behaviour fix in the locked type system, no member
  added. The other catches of `TargetInvocationException` are over other reflection.
- `item/setting/this.cs` is back to what it was at 918a8baab; the request's setting makes its own 16 kb.
- The renamed names; no added member on the locked core since v6.

Not run: `./dev.sh full` and `plang --test` (the coder's gate on `3966e7fe2` stands; only reports follow it).
