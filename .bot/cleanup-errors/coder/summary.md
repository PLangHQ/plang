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

## After the review

**The cache key (item 2).** A built step's key missed what its variables hold: a call's option from a `.pr` is an unread source, and a
message's content is never filled through its type. Now an option that holds variables adds its text as written, then what each variable
holds, written whole once into one running digest. A value is walked before it is written, so a file in a list counts by its content and a
held action by what it would run with. A pin holds the cost of 1,000 rows under two digests of them
(`ItsKey_TakesOneDigestOfWhatAVariableHolds`). The pins read their action from `.pr` text.

## What a step can read of what it is handed, and the key

After security's review. The key is `goal/step/action/this.Fingerprint.cs`; every pin is in `CacheWrapTests` and reads its step from `.pr` text.

**A value (what `Data.Copy` carries, and what a hop reads)**

| Read as | In the key | Pin, or why it can't change an answer |
|---|---|---|
| the value, `%x%`, `%x.a%`, its rows | yes, its store write (sensitive characters too) | `ItsKey_ReadsTheVariablesOfABuiltOption` |
| type, kind, strict, template | yes, in the same write | `ItsKey_ReadsAValuesType` |
| not there / null / can't be read | yes: `none`, a null's write, `unread` with key, message, status | `ItsKey_ReadsAValuesType`, `ItsKey_ReadsWhyAValueFailed`. A failure's id, time and place are new each time it fails |
| `%x!note%` (properties) | yes, also on a row, an entry, an added member | `ItsKey_ReadsTheProperties` |
| `%x.lang%` (added by a program) | yes, same places | `ItsKey_ReadsTheProperties` |
| `%x!signature.identity%` | yes, the signer's public key, same places, and which row | `ItsKey_ReadsWhoSigned`, `ItsKey_ReadsWhichRowWasSigned` |
| the signature's contracts (not read by name; `verify` compares them) | yes, same places, as a set and case aside, which is how `verify` compares them: another order is the same key | `ItsKey_ReadsWhatASignatureAsserts` |
| its `Data` | it is the value signed, which is in the key | |
| its `Algorithm` | no | not read by name, and no action asks it once the arrival is checked |
| its `Nonce`, `Created` | no | new at each signing, so every read would miss. Not read by name; the arrival check uses them before any step runs |
| its `Expires` | no | a time counted from the signing, so new each time too. It answers only through `expired` |
| `%x!signature.expired%` | no | the clock. A cached step with a `verify` in it still answers true after the signature has expired: that is what caching does, so a step that checks a signature shouldn't be cached (docs say so) |
| its `Hash` | no | covers the value, which is in the key |
| its `Signature` bytes | no | new at each signing; checked at arrival |
| the signer's name | no | the app's own word for the key that is in the key; a rename shows when the entry ends |
| what it came from (`%x!path%`, `is file`, `is json` on a dict read from a file) | yes, each value it came from, written | `ItsKey_ReadsWhereAFileIs` (read = true) |
| `%x!name%` | the variable's own name, in the text the step wrote; a row's in its record | `ItsKey_ReadsTheTextAroundAVariable`, `ItsKey_ReadsNames` |
| `!handled`, `!returned`, `!returnDepth`, `!snapshot` | no | how the run that made the value went on; not facts of the value, taught to no step |
| `%x!created%`, `%x!updated%` | no | new each time a variable is set, so every read would miss |
| `!parent`, `!context`, `!isInitialized` | no | plang's own bookkeeping. The actor is in the key by name |

**A file or a url**

| Read as | In the key | Pin, or why |
|---|---|---|
| its content | yes, what it reads into | `WithNoKey_AFileThatChanged_HasItsOwnAnswer`, `ItsKey_ReadsAFileInAList` |
| `!bytes` (two files that parse to the same) | yes | `ItsKey_ReadsAFilesBytes` |
| its path, and so name, extension, kind, mime, host | yes | `ItsKey_ReadsWhereAFileIs` |
| a url | as a file: what it holds, asked for once per reference | `ItsKey_ReadsWhatAUrlHolds_AskedOncePerReference`; a cached read and a cached step that takes the page, run twice, ask once: `ACachedRead_AndACachedStepThatTakesIt_AskOnce` |
| a file a property holds (`%x!of%`) | what it holds | `ItsKey_ReadsAFileAPropertyHolds` |
| `!size` | through the bytes | |
| before and after it was read | the same key | `ItsKey_OfAFile_IsTheSameOnceItWasRead` |
| variables in it (`read …, resolve variables`) | yes, what it renders to now | `ItsKey_ReadsTheVariablesOfAFileThatHoldsThem` |
| dates, `exists`, what `file.*` asks of its path | no | no fact of the value holds a date: a goal that asks the disk reads the outside, as a goal that queries a table does |
| `!isLoaded` | no | whether plang has read it yet |
| an image's and a folder's path | yes | `ItsKey_ReadsWhereAnImageAndAFolderAre` |

**An option, by its kind**

| Option | In the key | Pin |
|---|---|---|
| names a variable, on an action whose answer may be kept (the 11 reads) | its name and what it holds | `ItsKey_ReadsWhatANamedVariableHolds`, `WithNoKey_AJoinedListThatChanged_HasItsOwnAnswer` |
| names a variable, on one that isn't cacheable (`variable.set`) | its name | `ItsKey_LeavesOutWhatTheWrittenVariableHeld` |
| a value, or text around variables | as written, and what each variable holds | `ItsKey_ReadsTheTextAroundAVariable`, `ItsKey_ReadsTheVariablesOfABuiltOption` |
| an action it holds (a call) | what it would run with | `ItsKey_ReadsTheVariablesOfACall`, `…OfACallAVariableHolds` |
| left to a setting / frozen at build / given by C# | yes, each | `WithNoKey_AChangedSetting_…`, `ItsKey_ReadsTheFrozenDefaults`, `ItsKey_ReadsWhatCSharpGave` |

`foreach` names its item and is cacheable, so what that variable held before counts too: at worst a miss, never a wrong answer.

**A channel's `Encryption` and `Signing`** are refused when given (`EncryptNotSupported`, `SignNotSupported`, 501), in
`channel/type/goal/this.cs` `Create`, before anything is registered; the channel that stood under the name still stands. The
constructor's `encryption` and `signing` parameters are now unused: taking them out moves the locked surface, so they stay.

**From the tester:** an empty `Message` filter matches no error (`module/on/error.cs`; an empty `Status` or `Key` already matched none);
a saved row `{choice, gone}` answers `UnknownType` (`type/reader/Record.cs`); the assert pins make each side unreadable alone.

**Nothing in play is unset** (decision 13). `%!error%`, `%!event%` and `%!test%` with none current are null to `if` and `assert`, and
`set` refuses them (`VariableNotFound`). `type/node/current/this.cs`, `shortcut/this.cs` (a goal that really fails is still that failure),
`variable/code/Variable.cs` (the build asks whether a name is a shortcut, without running it). A text keeps an unset `%!x%` as written,
its own standing rule, where it wrote a made-up error before. `%!goal%` with no goal running reads as a null, so `set` takes it.

**`assert` reads each operand once**, and judges and shows what that read gave.

## Gate (`dev.sh full`)

- C#: every suite green but the known red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root reads a mode-0 file).
- plang: 334 tests, 333 pass, 0 fail, 1 skipped.

## Limits

- The default cache key does not see a variable a called goal reads without being passed it, nor a template file an action opens by its path that uses one.

## Asked only: `save %orders% to file.csv`

A list of dicts is written as JSON into the `.csv` file, and the save succeeds:
`[{"id":1,"name":"a, b"},{"id":2,"name":"c"}]`. Nothing was built.

## Readers that take a type's name from data

- Fixed: `type/reader/Record.cs`, `type/serializer/Reader.cs`, `type/item/list/serializer/Reader.cs`.
- Safe: `formal/reader.cs`, `type/this.cs` (by identity), `loop/foreach.cs` and `list/kind/this.cs` (ask `Contains` first), `screen/type/screen/this.cs` (two fixed names), `path/this.cs` (a type the app already answered).

## What's left

- Docs: `io-channels.md:64,75,76,240` still describe `Encryption` and `Signing` as working.
- Review: codeanalyzer reads the key against the table, then security probes again.
