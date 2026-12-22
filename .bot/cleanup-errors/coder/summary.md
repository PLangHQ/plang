# cleanup-errors — coder

**Version:** v1. Plan: `.bot/cleanup-errors/architect/plan/start.md`.

## What this is

Places where plang gave a wrong answer and said nothing. Each now answers, or refuses and says why. One commit per item, a red test first in each.

## What was done

| # | Before | Now | Where |
|---|---|---|---|
| 1 | `encrypt` / `decrypt` answered their input unchanged | both refuse (`EncryptNotSupported` / `DecryptNotSupported`, 501) | `module/crypto/encrypt.cs`, `decrypt.cs` |
| 2 | a cached step with no key was kept by goal and step alone, so another value got the first one's answer | the key is who runs it, where it stands and a digest of what it runs with; a named key that holds nothing is `CacheKeyEmpty`, a value with no written form is `CacheKeyNeeded` | `goal/step/action/this.Fingerprint.cs` (new), `module/on/cache.cs` |
| 3 | an `on error` filter that read to no value matched every error | it matches nothing | `module/on/error.cs` |
| 4 | a saved setting of a type the app no longer holds stopped the start | that row is unreadable, named as such, and the app starts | `type/reader/Record.cs`, `type/serializer/Reader.cs`, `type/item/list/serializer/Reader.cs` |
| 5 | `llm.query` with OnStream asked OpenAI and never called its goal | refuses before asking (`StreamNotSupported`, 501) | `module/llm/code/OpenAi.cs`, `Live.cs`, `Saved.cs` |
| 6 | an enum written `"a, b"` or as a number no member has was read as some option; `--debug=Start` gave a type error | refused, naming the options; the message names `--debug.setting.<option>=…` and lists them, for any member that holds settings | `type/item/kind/reflection/this.cs`, `actor/serializer/Snapshot.cs`, `module/start.cs` |
| 7 | a question or an assertion over a value that couldn't be read was answered as if it were empty | the read's own error is the answer; an unset variable stays null | `data/Operator.cs`, `module/assert/code/Default.cs`, `type/item/text/this.cs` |

Item 7 asks each side through `Data.Held()`, the door equality and truth already used:

```csharp
var container = await left.Held();
if (!left.Success) return Failed(left, context);
```

Found by item 7's pin: null was read as the word "null", so `if %unset% starts with "null"` and `if "null" contains %unset%` were true. Null is now in no text.

## Tests changed, not only added

- `CryptoV1PassThroughTests` pinned the pass-through; replaced by `EncryptRefusesTests`.
- `Wrap_DefaultKey_DerivedFromGoalPathAndStepIndex` pinned the old key's spelling; removed.
- `ANamedKey_SpelledAsAStepsOwn_DoesNotFindItsAnswer` spells the key through `Fingerprint`.
- `QueryCallbackTests`: the two OnStream tests became `Query_OnStream_RefusesBeforeItAsks`.

## Gate (`dev.sh full`)

- C#: every suite green but the known red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root reads a mode-0 file).
- plang: 334 tests, 327 pass, 1 skipped, 2 have no `.pr` (below), **4 fail, from item 7**:
  `app/callstack/HandledFlagSetWhenRecoverySucceeds`, and in `module/on/error` `RetryFirstReturnsRecoveryValue`,
  `GoalFirstReturnsRecoveryValue`, `MultiActionRecoveryLastActionPropagates`.

**Open, the architect's:** all four end with `assert %!error% is null` where no error is in play. Reading it there fails
("no error is current", `NotFound`), and `ErrorVarIsNullOutsideHandler.test.goal` says it "never reads as null". `if %!error% is null`
fails the same way, and did before this branch; `assert … is null` passed only because it dropped the failure.

## Limits

- The default cache key does not see a variable a called goal reads without being passed it, nor a template that uses one.

## Asked only: `save %orders% to file.csv`

A list of dicts is written as JSON into the `.csv` file, and the save succeeds:
`[{"id":1,"name":"a, b"},{"id":2,"name":"c"}]`. Nothing was built.

## Readers that take a type's name from data

- Fixed: `type/reader/Record.cs`, `type/serializer/Reader.cs`, `type/item/list/serializer/Reader.cs`.
- Safe: `formal/reader.cs`, `type/this.cs` (by identity), `loop/foreach.cs` and `list/kind/this.cs` (ask `Contains` first), `screen/type/screen/this.cs` (two fixed names), `path/this.cs` (a type the app already answered).

## What's left

- plang-builder: build `test/module/on/cache/EachValueHasItsAnswer.test.goal` and `EachGoalHasItsAnswer.test.goal`; they have no `.pr`.
- plang-builder: teaching for encrypt / decrypt, `on/cache.examples.md`, llm.query's stream text, `docs/modules/llm.md:133`.
- Review: codeanalyzer, then security (1, 2, 4).
