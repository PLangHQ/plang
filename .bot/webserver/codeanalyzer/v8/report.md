# webserver, codeanalyzer v8: stage 2 run 2, the fixes after v7 (e43450d3e..165d23d67)

**Verdict: NEEDS WORK (FAIL, the coder).** Nothing for the builder. v6 and v7 covered the run up to `e43450d3e`.
Probes were a throwaway C# test on a real port (deleted) and temporary edits of `type/request/this.Data.cs`
(reverted).

## Blocking

### 1. One header makes a request skip `after request`, and nobody is told (pattern: one question, one answer)

`PLang/app/module/webserver/type/request/this.Data.cs:62` lists which exceptions of reading a body are caught.
`Content-Type: text/plain; charset=utf-7` with any body throws `NotSupportedException`, which isn't listed.

| `write out %!user.data%`, then | utf-8 | utf-7 |
|---|---|---|
| answer | 200 | 500 with a number |
| `after request` ran | yes | **no** |
| error channel | | **empty**: the number finds nothing |

Why it is more than a wrong status: the read is kept in `_reading`, which is then faulted. `Close()` (line 54) awaits
it, and `End` (`this.cs:232-238`) calls `Close` outside its `try`. So `End` throws, `Run` skips the report, the
events after the request and `Settle`, and `Start`'s own catch calls `End`, which throws again, out of a method that
says "nothing is thrown". So any visitor can leave an `after request` log or audit goal unrun. By reading, a goal
that recovers from the failed write gets its 200 and skips the same things.

My miss: the line is from `d27b8e6e20`, and v6 and v7 read it.

**Fix, tried** (both probes 400, `after request` ran, channel told; `IncomingTests` 44 of 44, `AnswerTests` 107 of 107):

```csharp
catch (System.Exception ex) when (ex is global::app.error.AppException or IOException or InvalidDataException
    or System.Text.Json.JsonException or System.InvalidOperationException or System.NotSupportedException)
{ ... a Refusal, as now }
// what else goes wrong is the app's own, and the read never faults
catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
{
    return context.Error(global::app.error.@this.FromException(ex));
}
```

The second catch is the root: `Close` must never meet a faulted read. The first addition only makes utf-7 the
visitor's 400. Test with `after request` bound, and assert that it ran.

## To fix in the same round (test only)

### 2. No test holds the `AppException` arm

Line 62's `global::app.error.AppException` and line 66's `list = [...]` can both go with `IncomingTests`,
`AnswerTests` and `ErrorTests` green. The arm is live: a JSON body
`{"@schema":"data","type":"nope","value":1}` answers 400 with it and **500** without it. One case in `IncomingTests`.

## v7's findings: both closed

1. A failed step under a returning event: told to the channel (`event/on/after.cs:38`), tested both ways.
2. Two unreadable parts: `request.Refusal`, born as one; both `_refused` fields, `path.Refused` and the
   `Interlocked` are gone. Tested in both orders.

## Checked and clean

- `Refusal`: an internal kind of `error` in the module. No added member on the locked core; the surface golden is
  unchanged since v7.
- `field/list`, `body`, `path`: the refusals are born as `Refusal`; the query still answers 400 by both names.
- The coder's "told twice" (a failed request whose `after request` goal returns two levels up): as they describe,
  by reading; harmless, not a finding.

## For the architect (no code)

- **Bench**, planghost, `165d23d67`, one round: root birth 2095 KB (v7 2098), root request 3207 KB (v7 3212, r3 3155),
  sub 35 / 180 KB, ms inside the band. The diff holds nothing, so held memory wasn't rested. The decisions row on
  run 2's bytes (`coder/v8/result.md`) still isn't written.
- **Backlog, not this branch's:** a JSON body `{"a":1e999999}` reads as infinity, and writing it out fails the
  request with 500 (`.NET number values such as positive and negative infinity cannot be written`). It is told on
  the channel.

Not run: `./dev.sh full` and `plang --test` (the coder's gate on `e5ff727ea` stands; only reports follow it).
