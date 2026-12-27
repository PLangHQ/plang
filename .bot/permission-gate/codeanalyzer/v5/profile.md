# Profile of an ask: a9c694df2's code against runtime2 3911f1222

Bytes only. **measured** = the runtime's allocation ticks by type (sampled), 100,000 asks, or a logged request (all
temporary edits reverted). **read** = from the code, not run. "Cut saves" figures are estimates.

## 1. A root request's asks (measured)

**30 asks a request**, the same every request. 5 `.pr` files, each asked **4 times** (5 for the two event goals when the
second load checks freshness), in `goal/list/this.cs`:

| Ask | From |
|---|---|
| `exists` | `Unbuilt` |
| `stat` | `Decode` |
| `stat` (inside `read`) | `Read` |
| the bytes | `content.Decode` |

(plus `stat` from `IsFresh` for the two event goals), 6 on the event folders (`event/list.Files`: os `exists` twice and
`list` twice, the app's `exists` twice), 2 `exists` on `.goal` files.

The loader's three calls are there on runtime2 too (read). One ask that opens, stats and reads a `.pr` would take the 30
to about 18; an ask costs 9-12 KB **whole**, so that is some 100 KB, more than the branch's growth. **This is the
largest cut.**

The request's growth, +81 to +100 KB: about 35 KB is the app's birth (reflection objects: more types in the assembly;
not an ask; I'd leave it), the rest 30 asks at about 2 KB.

## 2. One ask's growth, `exists`: +2,090 B (6,538 → 8,629; `stat` +1,690, `read` +1,690) (measured)

| # | What | B | Cut |
|---|---|---|---|
| 1 | **The held-folder stat:** `FileInfo` +429, strings +347, `char[]` +78, `SafeFileHandle` 65, the parent's path object +79, `Folder` 49 | ~1,050 | `IsThere` by `readlink` into a stack buffer, compared as bytes (no `FileInfo`, link string or `char[]`); `FileInfo` once for the entry. ~400 |
| 2 | **The yes made twice** (your guess, right): a second `data<path>` 212, `Task<data>` 155, `Func` 67, closure 34; the `place` 108 | ~520, all of the gate's growth | the base gate asks one virtual "what a yes answers", and the file's answers `Ok(new Place(..))` there: one data, no `Use`. ~400 |
| 3 | **`Touch`:** `Func<place,Task>` 127, `Task<data>` ~210, closure 47, the lambda's `Func` | ~400 | a plain async method: return unless the answer is a yes, open it, `try`. No `Use`, no closure. ~250 |
| 4 | `StatInfo` 67 and a size 37 that `exists` throws away | ~100 | `exists` asks whether it is there, with no `StatInfo`. ~100 |
| 5 | `Stat`'s local function `Said` captures `context`, a closure on every call | 58 | pass `context` to a static one. 58 |

1 to 5 together: about 1.2 KB of the 2.1 (estimate).

## 3. Older, and larger than the above (read, types measured)

The gate alone costs **6.4 KB** an ask on runtime2 (6.9 here): strings 1.9 KB, `char[]` 630, `string[]` 700, LINQ
iterators 550. By reading: `filesystem.Relative` builds `os.Combine("system")` on every call, `IsStore` splits the path
and each part, `Holds` concatenates the folder's separator. Caching the system path and scanning spans would likely take
a few KB from every ask. Not the branch's, but in files it touched.
