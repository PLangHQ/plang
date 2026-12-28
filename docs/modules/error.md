# Error Module

Throw errors with `error.throw`, handle them with `on.error` (written as `on error ...`).

## Actions

### throw

Throw an error that stops execution of the current goal.

```plang
- throw error 'Something went wrong'

/ With a status code
- throw error 'Not found', status code 404

/ With a custom error key
- throw error 'Invalid input', key 'ValidationError'
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Message | string | yes | — | Error message |
| StatusCode | int | no | 500 | HTTP-style status code |
| Key | string | no | "UserError" | Error key for matching |

## Error Handling — `on error`

Error handling is a **clause**: write it after the action it guards. It is the `on.error` action, and it answers when the action before it fails.

```plang
/ Ignore the error and continue
- throw error 'something went wrong', on error ignore

/ Call a goal on error
- read 'missing-file.txt' into %data%
    on error call HandleError

/ Retry up to 3 times before giving up
- call !RiskyOperation
    on error retry 3 times

/ Retry, and call a goal if retries are exhausted
- call !RiskyOperation
    on error retry 3 times, call HandleFailure
```

Because a clause belongs to a **single action**, two actions in the same step get two independent handlers:

```plang
- call MayFail
    on error call MarkHandled
- call AlwaysFails
    on error ignore
```

What `on error` runs is a chain of actions like a step's own: a loop in it runs what follows it once for each item (`on error foreach %admins%, call Notify admin=%item%`), and a clause on one of its actions takes effect there, so an `on error` of its own answers that action's error.

### Match filters

By default `on error` catches every error from the action. You can narrow the match by status code, key, or message substring:

```plang
/ Only handle 404 responses
- http get 'https://api.example.com/users/%id%'
    on error status 404 call HandleNotFound

/ Only handle errors with a specific key
- validate %payload%
    on error key 'ValidationError' call FixInput

/ Only handle errors whose message contains 'network'
- call !RemoteCall
    on error message 'network' call RetryLater
```

Multiple filters can combine — all must match. If no filters are supplied, all errors match.

A step can also say which error it means in its own words, and the builder writes plang's key:

```plang
- delete folder 'retry', recursive, ignore if not found
```

This builds as `on.error(Key="NotFound", Ignore=true)`, so any other error still stops the step. The common keys:

| Key | The error it means |
|---|---|
| `NotFound` | what the action works on isn't there |
| `PermissionDenied` | it isn't allowed |
| `Timeout` | it took too long |

A step that names no particular error (`on error ignore`) has no key and takes every error.

A filter the step gives has to hold something. One that can't be read, or is empty (`on error status %s%`, `key %k%` or `message %m%` with the variable unset or empty), takes no error: the error goes on as if this handler weren't there. When the variable was never set, the `VariableNotFound` for it is listed with that error.

### Passing the error to the handler goal

When an error goal is called, the original error is passed as `%!error%`:

```plang
CaptureError
- set %capturedMessage% = %!error.Message%
- set %capturedKey% = %!error.Key%
- set %capturedStatus% = %!error.StatusCode%
```

Outside a handler there is no error, and `%!error%` is empty: a text prints nothing for it, and `set %last% = %!error%` leaves `%last%` empty. `%!event%` outside an event and `%!test%` outside a test work the same way.

```plang
- if %!error% is empty, write out 'all fine'
```

A member of it is empty too (`%!error.message%`), so a mistyped one (`%!error.mesage%`) is found only while there is an error.

### The goal decides whether the error is over

A goal called by `on error` that doesn't throw is taken to have fixed the error, and its answer is the step's. A goal that only logs ends with `throw %!error%`, so the step still fails:

```plang
LogIt
- write out "failed: %!error.message%"
- throw %!error%
```

### What an error holds besides its message

`%!error.detail%` is a dict of what is particular to the error: for a refused http request, `%!error.detail.body%` is the body the server answered. When data doesn't fit a [schema](../../Documentation/v0.2/schema.md#when-data-doesnt-fit), `%!error.validation.list%` holds every problem, each with its `field`, `rule` and `message`.

### Retry + goal ordering

When both a retry count and an error goal are supplied, the `Order` parameter says which runs first:

- **`retry first` (default)** — retry up to `N` times; only if every retry still fails does the error goal run.
- **`goal first`** — fix, then retry: call the error goal, then retry. A retry that succeeds is the answer; if none does and the goal succeeded, the goal's result stands.

Final fallback: `on error ignore` clears whatever error remains after retry and goal both fail.

The error goal has its own `%!data%`, first what the failed action found, and its steps don't change yours: a retry of `save %!data% to 'out.txt'` saves what the first try would have.

**Parameters of `on.error`:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Status | status | no | — | Match errors with this status |
| Key | text | no | — | Match errors with this key (case-insensitive) |
| Message | text | no | — | Match errors whose message contains this text |
| Recovery | actions | no | — | What runs when a matched error occurs, such as a goal call |
| RetryCount | number | no | — | How many times to run the action again |
| RetryOver | duration | no | — | The time the retries are spread over |
| Order | choice | no | RetryFirst | `RetryFirst` or `GoalFirst` |
| Ignore | bool | no | false | Carry on past the error after retry and recovery |

## Error Propagation

When an action fails and nothing catches it, the error bubbles up:

1. Action fails → its `on error` clauses are asked, in the order written; the first whose filters match takes it
2. Error not consumed → step returns the failure → goal fails
3. Goal's caller has no handler → program stops with error output

## Examples

### Validation with Errors

```plang
Start
- set %age% = -5
- if %age% < 0 then call RejectAge
- write out 'Age is valid: %age%'

RejectAge
- throw error 'Age cannot be negative', key 'ValidationError', status code 400
```

### Graceful Error Handling

```plang
Start
- set %beforeError% = true
- throw error 'something went wrong', on error ignore
- set %afterError% = true
- write out 'Both steps ran: %beforeError% and %afterError%'
```

Output:
```
Both steps ran: true and true
```

### Retry with Error Goal Fallback

```plang
Start
- set %counter% = 0
- call IncrementAndFail
    on error retry 3 times
    on error ignore
/ Original + 3 retries = 4 attempts
- assert %counter% equals 4

IncrementAndFail
- set %counter% = %counter% + 1
- throw error 'intentional failure'
```

See also:
- `Tests/Modules/Modifiers/OnErrorCallGoal.test.goal`
- `Tests/Modules/Modifiers/OnErrorRetry.test.goal`
- `Tests/Modules/Modifiers/PerActionErrorScope.test.goal`
