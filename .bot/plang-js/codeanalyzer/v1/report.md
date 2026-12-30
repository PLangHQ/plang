# codeanalyzer v1: plang.js stage 1

Judged `81280d25d` against `runtime2` `bd90c71a3`. **Verdict: NEEDS WORK (FAIL). Next: coder.**

The shape is good: a type per folder, reading and writing on the value, one reader of our own, C#'s names. Four
behaviours are wrong, all confirmed by running them, and each is small to fix.

Patterns (`obp-patterns.md`): 1 (saved and read back) for finding 1; 11 (ready before use) for 2 to 4; 2 and 12
(behaviour by case, one question one answer) for 5.

Probes were throwaway (`ZzProbe.cs`, `zzprobe.ts`), removed; nothing but `.bot/` is changed.

## Blocking

### 1. A null property from plang arrives as a dict, and goes back as one (pattern 1)
`js/plang/app/type/item/property/list/this.ts:15-31`

`PropertyList` reads and writes with the **dict entry** rule. C#'s property list doesn't
(`type/item/property/list/this.cs`): it writes each property as its whole record, reads each with the data reader, and a
bare `null` there means "not there". A null property is `{"value":null}`, with no type, so the entry rule takes it for a
dict with one key.

```
plang wrote:          "property":{…,"note":{"value":null}}
page reads note as:   dict  {value: null}
page wrote:           "note":{"type":{"name":"dict"},"value":{"value":null}}
plang reads back:     note type=dict
```

Fix, both halves:
- **read:** a property is read by the data reader, not `Entry.read`; a bare `null` is not there.
- **write:** `property.output(writer)`, not `property.entry(writer)`. With the read fixed alone, a null property would
  go out bare and plang would read it as not there.

Dict and list entries keep the entry rule. Test: a null property, plang → page → plang.

### 2. A database that answers late gives the user another identity (pattern 11)
`js/plang/app/store/this.ts:7,44-55`

After 3 s without an answer, `#open` resolves to "no database" and that is memoized. The key is then looked for in
memory, none is there, and a new one is made. With a key already kept, and the open answer delayed 4 s:

```
first=D_r7B--M…   second=FKpmJ_Oc…   same=False
```

The identity is the public key, so a slow device or a tab holding the database makes the user somebody else, with no
error. `onerror` does the same (for example `VersionError`, once a later plang.js raises the version and an old page
opens). The late connection is also left open.

This needs a decision, because the code can't tell "slow" from "never answers":
- **(a)** a database that is there but silent fails the signing with an error (identity stays stable; the browser that
  never answers can't sign);
- **(b)** as now, and accept a temporary identity.

A browser that **refuses** (`open` throws) can keep today's memory key under either. I'd take (a). Whichever is chosen,
`ABrowserThatKeepsNothing_SignsWithOneKey` stays, and the choice gets its own test.

### 3. `Store.add` overwrites when there is no database
`js/plang/app/store/this.ts:26,28`

The summary says "keeps `value` under `key` unless something is kept there". In memory it replaces:
`add('t','k',1)` then `add('t','k',2)` answers `1`, then `2`. The database arm keeps the first. Today only
`Identity.#pending` hides it. Fix: set in memory only when the key isn't there, in both lines.

### 4. A deleted source leaves its built file
`plang.js.targets:50-57`

The comment says "made anew, so a file whose source is gone goes too". The target's `Inputs`/`Outputs` skip it when a
source is only deleted, since no input is newer. Run: add `app/zzprobe.ts`, build, delete it, build:
`zzprobe.js` is still in the output. A renamed or removed module keeps being served from an old output folder.
Fix: make the list of sources an input (write it to a file under `obj/` with `WriteOnlyWhenDifferent`), or drop
`Inputs`/`Outputs`.

## Fix in the same branch (small)

### 5. `Null.create` decides that a value is already a value (patterns 2, 12)
`js/plang/app/type/item/null/this.ts:11-14`, `type/list/this.ts:45-51`

`Null.create` returns any `Item` it is given, so it must be first in `classes`, and its answer is typed `Item`, not
`Null`. It also makes `Error.create` (`error/this.ts:36`) dead: it can never be reached with an `Error`. "`raw` is
itself when it is one" is what `TypeList.create`'s own comment says, so the line belongs there:
`if (raw instanceof Item) return raw;`. `Null` then takes only `null` and `undefined`.

### 6. `Error` is a value that is changed after it is made
`js/plang/app/error/this.ts:17-21,61-65`

`Item` says it never changes. `Error` has two public writable fields and a public mutable `Error[]`, filled after
construction (late stamp, naked collection). Pass them to the constructor and make them `readonly`
(`readonly Error[]`).

### 7. Names
- `store/this.ts:21`: `isKept` holds the row count, or nothing when there is no database. It is no boolean.
- `type/item/serializer/json.ts:21`: `#isRecord(at)`; `at` is a reader.

### 8. Older, in a touched file (boy scout, from before this branch)
`PLang/app/module/browser/type/cdp/this.cs:90` rebuilds a caught Error into a message
(`InvalidOperationException($"… {answer.Error?.Message}")`), which CLAUDE.md bans. `throw new AppException(answer.Error)`
keeps it whole; `Listen`'s catch filter (`:123`) doesn't cover this path, so nothing else moves.

## Nits, the coder's call
- **A signed Data one level under the depth limit can't be read back.** `writer.ts` counts from the record, and the
  signature layer adds a level: at 31 nested lists the unsigned text decodes, the signed one is refused (run).
- **`data.signature` is publicly writable**, and `encode` writes the signature's kept record, not the Data holding it.
  `other.signature = signed.signature` sends `signed`'s content. C# writes the layer over the bearer and its setter is
  internal. By reading.
- Base64 of bytes is written twice (`signature/this.ts:69`, `signing.ts:21`).
- A number's grammar is written twice (`reader.ts:74`, `number/this.ts:29`).
- `Identity` is two things behind `#store === null` (`identity.ts:15-33`), with `''` as the unused key.
- `PLang.Tests/Wire/js/plang/Page.cs:258`: `method === 'generateKey' ? 0 : 0`.

## Test gaps
Nothing fails if these lines go: `Error`'s cause `list`, `fixSuggestion` and `helpfulLinks` (read and write), a status
written as `{code, text}`, a nested type kind written whole, `NoPrivateKey` (sign with a received identity).

## Shape smells
| smell | hit |
|---|---|
| glued name | no (the compounds mirror C#) |
| creative name | yes: 7 |
| naked collection | yes: 6 (`Error.list`) |
| middleman | no |
| cross-file lock | no |
| stored twice | nit: base64, number grammar |
| split lifecycle | no |
| flat copy | no |
| raw hand-off | no |
| stray helper | nit: `Signature.#base64` |
| broken seal | no |
| opened box | no |
| clr leak | no |
| late stamp | yes: 6 |
| envelope | no |
| fork | nit: `Identity` |
| eager placement | no |
| second answer | yes: 5 |
| verb+noun | no |

## Per file
- **NEEDS WORK:** `store/this.ts` (2, 3, 7), `property/list/this.ts` (1), `null/this.ts` and `type/list/this.ts` (5),
  `error/this.ts` (6), `plang.js.targets` (4), `cdp/this.cs` (8, older).
- **CLEAN or nits only:** the rest of `js/plang`; `number/kind/long` and `decimal` (the throw on text is a
  `FormatException`, tested); `dev.sh`; the two project imports.

## Locked core
No non-private member added. The C# changes are inside existing overrides.

## Bench
**Not run.** The load on planghost was 59 to 74 for the whole review; `run.sh` waits for under 3 and a row would say
nothing. The diff touches the build (`tsc` in the console and Wire builds) and, slightly, number reads. Still owed.

## Tests
I didn't repeat the full run (the coder's on `0eda17149` is the gate; `81280d25d` adds only `.bot/`).

## Open
- Finding 2: (a) or (b). Architect, maybe Ingi.
- Writing a large number as text (brief item 4) is still unbuilt and waits on the architect's yes for one line of the
  pinned surface (`coder/v1/result.md`). I read the proposal's claim as sound; it isn't reviewed code.
