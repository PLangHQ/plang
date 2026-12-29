# builder — equal-and-empty (v1)

## What this is
The builder's side of the branch: `\%` is a plain `%`, one meaning of "empty", one `assert.compare` in place of the
ten assert actions, and tests for modules that had none.

## What was done
- Parts 1, 2A, 3 and 2B: the goals under `test/` that assert are rebuilt on `assert.compare` (541 `.pr` files use it).
- Teaching: `is null` is `isempty` (condition); `list<path>` is written `{name, kind}` (variable.set); `assert.compare`
  (description, notes, examples); `code.list` says when its Type is written; terminal says it waits for and stops a
  program; adding to a variable is `list.add` unless that step's `=> types` says text (variable.set).
- The decider's templates offer only `compare` of the assert module while the ten old actions are still in C#.
- Every build is judged step by step in `Tools/Build/record.md`.
- Whole suite at d301f9e44: 542 total, 539 pass, 0 fail, 2 stale, 1 skipped (before: 541 pass, 0 stale, 1 skipped).

## Left out: nine goals keep their old `.pr`
The ten old actions can't be removed until these are settled.

| goal under `test/` | what differs |
|---|---|
| app/callstack/Audit | `foreach …, on error set …`: on.error moved from the call to the loop; passes |
| app/type/duration/KeepsItsKind (stale) | the set of "PT5M" as duration now types its Value duration, and `%iso!type.kind%` is empty; also with assert.equals |
| module/channel/event/addonask/Start | the event's When was after, now before; the step says neither |
| module/crypto/providerswap/ProviderSwap | "set the crypto provider as default": Name came "crypto"; fails |
| module/file/list/Cut3 | `assert %dir% is directory` came as a type check; fails |
| module/llm/LlmSchema | the Schema's shape changed, so the test asks the LLM something new |
| module/on/error/OnErrorRetry | "on error retry 3 times / on error ignore" came as two on.error; fails |
| plan/equal-and-empty/app/type/directory/AnEmptyFolder | `read 'bare'`: file.list became file.read |
| plan/kind-is-type/app/type/item/JsonIsItemsKind (stale) | `Operator="==", Right=null` is refused: "Right is missing" |

## Next
The architect rules on the nine. Then: delete the ten's markdown (`os/system/modules/assert`) and the two filter lines
in the decider templates, re-pin, push, and tell coder and architect the hash (the coder removes the C#).

## Open (backlog, with the architect)
- `wait for %program%` answers `task.wait` first, and comes right on the retry.
- `code.list()` without Type about 1 in 20.
- Whether `%file% exists` can mean the file.

## Code example
`assert %retries% is at most 3, "gave up in time"` →
`assert.compare(Left=%retries%, Operator="<=", Right=3, Message="gave up in time")`
