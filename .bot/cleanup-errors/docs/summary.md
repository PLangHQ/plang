# docs — cleanup-errors

**Version:** v1.

## What this is

The branch makes plang answer or refuse in places where it gave a wrong answer and said nothing. This pass documents what a developer now sees.

## What was done

| Subject | Page |
|---|---|
| encrypt / decrypt refuse | `docs/modules/crypto.md` |
| a channel's encryption and signing are refused | `docs/modules/channel.md` (new), `Documentation/v0.2/io-channels.md` |
| the cache key and its limits | `docs/modules/cache.md` (new), `Documentation/v0.2/architecture.md` "The step cache's key", `good_to_know.md` |
| `on error` filters, `%!error%` with none current | `docs/modules/error.md`, `architecture.md`, `events.md` |
| a value that can't be read in `if` / `assert` | `docs/modules/assert.md` |
| no streaming | `docs/modules/llm.md` |
| a saved setting of a type that is gone | `Documentation/v0.2/type-system.md` |

## What's next

The merge into runtime2 is Ingi's go (decision 18), done by the docs bot once the architect says security and the tester have passed.

## Example

```plang
- call GetPrice product=%product%, cache for 10 minutes, write to %price%
```
One entry per product, with no key named.
