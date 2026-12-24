# sensitive, stage 0: codeanalyzer v1

Reviewed: 589ad3b92 (merged 5e31a2d12), cut from d200c5ae4. **FAIL**, on one path the stage doesn't close. The diff itself is right.

The five production files were read whole. Patterns: **11** (lazy: a slice is decoded by the first write that needs it) and **12** (one question, "is this slice pasted into this write", answered by the element, `wire.Stands`, overridden by `template`).

## Findings

### 1. [12] A secret kept as a property still comes out in clear (High, older than this branch)

```
variable.set(Name=%kept%, Value="a")
variable.set(Name=%kept!token%, Value=%password%)
  … saved in the store, read back, written for others
```
Sent: `"properties":{"token":"Zq7xK-only-in-the-secret"}`. With a text value the receiver takes it (`arrives=yes`). Opened or unopened makes no difference. The same value never stored writes `"token":"****"`.

`type/item/wire/kind/plang/writer.cs:81` writes a leaf, final property as its bare token. In the store's view a secret's token is its characters, with no type, so it reads back as a text. A property that is a dict holding a secret is a typed row and stays masked.

Fix: a property goes bare only when its token says its type, as `View.snapshot.Record` already asks (`View.cs`, text/number/bool with no kind). A secret then keeps its row. No type check for a secret is needed.

### 2. Nothing pins the failed read in `wire.Write` (test gap)

`wire/this.cs`: replacing the `Load` check, the `try` and the `catch` with `await Decoded(writer.Context).Output(writer)` fails no test. So `MaterializeFailed` on a write, and the load a view asks for before it, are both unpinned.

### 3. A stored dict or list sent on unopened is now refused (measured, architect's decision 23)

With `Stands => true` (what runtime2 did), an unopened stored `{"a":1}` and `[1,2]` arrive. At 5e31a2d12 they are `DataHashMismatch`. Opened first, they were refused before too. Already decided: accepted.

## The architect's questions

**The snapshot exception is the same rule.** A value is written in its type's view when it has one, so this write's view is `Type.View ?? writer.View`, and bytes are pasted only into the view they were written for. No secret gets out through it: bytes labelled Snapshot come from the snapshot view, which writes a secret as null and leaves `[Sensitive]` out. `snapshot` is the only type with a view. Without `Type.View ??` the Modules suite dies of a stack overflow, so it is pinned.

**The template override** is safe: a container that rendered a secret is no longer a template. A dict and a list holding `%u%` and a secret, saved and read back, write `****`.

**Other places the store's bytes are labelled "written for others":** none that I found pasting them. Still `View.Out`: a plain `source`'s read (`source.cs:307`), the json kind's parse (`kind/json/this.cs:92`, reached by json content; a store round trip drops a dict's `json` kind, probed), a name type's read (`type/this.cs:365`) and `app.pr` (json content, no secrets).

## Speed

Bench, birth and request, against d200c5ae4 in the same sitting, load about 35, so only the bytes count:

| | d200c5ae4 | 5e31a2d12 |
|---|---|---|
| birth, sub app | 53 KB | 53 KB |
| birth, root | 2207 KB | 2208 KB |
| request | 246 KB | 242 KB |
| root request | 4080 KB | 4080 KB |

Held memory is flat at 2.1 to 2.2 MB. Nothing is outside its band.

The bench doesn't measure the changed path. A probe did: the same dict written 2,000 times from an unread slice.

| keys | pasted (bytes written for Out) | decoded (bytes written for Store) |
|---|---|---|
| 3 | 1.8 KB a write | 41 KB |
| 20 | 9 KB | 275 KB |
| 200 | 89 KB | 2.8 MB |

The two rows' bytes differ (the Out ones carry types), and times were taken under load, so read this as the order of size. Every write decodes again; nothing is kept. A step that writes its own large literal often pays it. Not blocking.

## Mutations (all reverted)

| Mutation | Caught by |
|---|---|
| `Stands => true` | 41 tests |
| no `Type.View ??` | Modules dies (stack overflow) |
| template's override answers as the base | 3 Data tests |
| formal writes any text's characters | `ABareSecret_WrittenInFormal_IsTheMask` |
| `.pr` read as `View.Out` | 2 round-trip tests |
| the build's answer read as `View.Out` | 12 Wire tests |
| no `Load` check and no catch | **nothing** (finding 2) |
