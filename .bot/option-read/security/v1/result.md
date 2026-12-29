# option-read: security review, v1

**PASS.** No critical or high. One medium for the coder, two low that are by design.
Judged 71ffec8a5 against runtime2 d26355f4e.

## Patterns

The shape is right: pattern 6 (one door) for `Value()`, pattern 3 (the choice on the element) for
`option<T>.Fail` and `Given()`. F1 is pattern 5 (a birth fact, not a search): "did the step write it" is asked two
ways in `Locate`, by presence in one line and by a non-null value in another.

## F1, medium: an `Environment` written as null lets the setting's environment into a clean, trusted start

`PLang/app/module/terminal/type/program/this.cs:122`

```csharp
var isStep = asking?.Property["Environment"] != null || ...
```

A step that writes `Environment=null` has no value of its own, so its option holds the setting's data. `isStep` is
true because the property is there, and the clean/trusted branch reads it with `View.Send.Given(environment)`.
The `named` loop skips `Environment` for a clean start, so the start stays trusted.

Run (temporary probe, an os goal read back from its .pr, `//bin/sh` outside the app, no grant, the actor's
`terminal.start.setting.environment = {FROM: "setting"}`):

| Clean | Environment | Result |
|---|---|---|
| true | written null | runs unasked, `FROM=setting` |
| true | left out | runs unasked, `FROM` empty |
| false | written null | PermissionDenied |

An `LD_PRELOAD` there runs a program's own code, unasked.

- **Reach:** latent. No shipped goal writes `Environment=null` with a clean start (`os/system/browser`: Screen and
  Window write values, Headless leaves it out). It goes High when one does.
- **Age:** older than the branch by reading (runtime2 has the same presence test and the same cascade). Decision 50
  says it is closed; it is closed only for a start that is not clean.
- **Fix, tried:**

```csharp
var isStep = asking?.Property["Environment"]?.Value is { IsNull: false } || environment.Peek() is { IsNull: false } && asking == null;
```

With it the first row gives `FROM` empty, and the terminal tests are 56 passed, 4 skipped, 0 failed. Reverted.
- **Test:** a clean row in `PermissionTests.AnOsGoalsNullOption_IsAsked_OnlyWhereASettingGivesIt`: it runs, and the
  setting's variable is not in the program's environment.

## F2, low, by design (decision 39): a saved cache key setting is one bucket for every empty key

`PLang/app/module/on/cache.cs:63`. `cache ... key %user.id%` with a null id now takes `on.cache.setting.key` when
one is saved, so every such user gets one shared answer. On runtime2, by reading, it was refused
(`CacheKeyEmpty`). With no setting it still is, and a field that isn't there is still refused. It takes someone
saving a key setting, which also gives that key to steps that name none.

## F3, low, by design (decisions 19, 25): a saved `permission.give.setting.always` makes an empty flag permanent

`give ... always %flag%` with a null `%flag%` takes the setting, so the permission can be for good where the step's
variable said nothing. Without the setting it is false. It is the same as the step leaving `Always` out. By reading.

## The five questions

1. **terminal:** F1. An empty variable makes the start the caller's (`Written`), so it is asked. A setting behind a
   null `WorkingDirectory`, `Clean`, `Keep` or `Parameter` makes it asked.
2. **secrets:** an option's own value is judged as before. A setting behind an empty option is judged entry by entry,
   as when the step leaves it out. A made-up secret given to Timeout, Header, MaxResponseSize, Separator, Status
   and Ignore reached no error text (seven probes).
3. **permission, signing, verify, resume:** nothing gives more than the step said, apart from F3. `sign`, `give`
   Expires and `verify` Contracts that are empty with no setting stop with `ValueRequired`. An unreadable Hash or
   snapshot now says why.
4. **cache:** F2. A key that can't be read is refused.
5. **call.clause:** goal and step are the caller's, so `AskedByOs` and the permission gate answer as before.
   `Action` answers the clause; a retry stands in the wrapped action's call.

## Not done

- semgrep: not installed here and no venv, so the static rules weren't run.
- No full sweep, as asked.
- `channel.set` is not built yet.

## Follow-up: 71ffec8a5 to 2978ec510

**PASS.** F1 is closed, and `channel.set` adds nothing a step that leaves the option out couldn't already get.

**F1 (2978ec510).** Run with an actor's environment setting `{FROM: "setting"}`:

| Goal | Clean | Environment | Result |
|---|---|---|---|
| os | yes | written null, or left out | runs, `FROM` empty |
| os | no | written null | PermissionDenied |
| the app's, granted | yes | written null, or a null variable | `FROM` empty |
| the app's, granted | no | written null, left out, or a null variable | `FROM=setting`, as left out |
| the app's, granted | no | written null, no setting | `FROM` empty |

A start that isn't clean now reads a written null as one left out: each setting entry is judged by itself (`View.Use`
to read, `View.Send` per entry), where before it was judged as the step's own. Who is trusted is unchanged.

**channel.set (95ff7678e), by reading.** An empty option takes `channel.set.setting.<option>`, which the generated
cascade already gives a step that leaves the option out. So a saved setting can give the channel a goal, a name or a
direction as it could before. A null dict entry is read as absent (`Create`'s `Setting`). `Encryption` and `Signing`
take the variable's name, never the setting's value, and a named key is still refused.

Tests run: terminal 62 passed, 4 skipped, 0 failed; option 99 passed. Probe removed.
