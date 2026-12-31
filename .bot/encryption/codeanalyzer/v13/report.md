# v13: encryption, decision 60 (23cc8140c..cbfb44c10): PASS

Reviewed at cbfb44c10. The decision 64 commits pushed since are not reviewed here.

## The three tries
1. **A write through `!` that changes signed content: not found.** `!type.*`, `!sender.name`, `!properties.a`, `!context.actor` are refused; `!created`/`!updated` are plang's own. `%s!kind% = "text"` on a dict writes a property, about the value, so the signature rightly stays.
2. **A note inside a run inside a signed list: the signature stays, and nothing is stale,** because the note never lands. `set %box[0].app.actor.list.user.context.variable.row.order!note% = "mine"` answers ok; reading it gives the old note or none; `verify` is ok and the bytes hold no "mine". Live run and read run alike. `.note` in the same place drops the signature and lands.
3. **An outside `properties` field:** skipped on a plain record. Read on a record typed `snapshot`, from any view. That is the run exception, and it is in the hash, so it is the signer's word, not one added on the way. In an action value in a signed message an injected field is refused (`DataHashMismatch`; the untouched message arrives).

## Findings

### 12, one question, one answer (not blocking)
"Is this a view plang keeps" is asked by comparing against `View.Snapshot` and `View.Store` at `data/reader/this.cs:94` and `:103`, `goal/step/action/serializer/Reader.cs:155`, `wire/kind/plang/writer.cs:132` and `signature/list/this.cs:73`. The write side of decision 60 asks the view (`View.Properties(data)`); the read side restates it. Two of the sites are new here. One member on `View` would answer it. That is an addition to a locked surface, so a proposal, not a fix on this branch.

### Lines no test holds (each mutated, all suites below green)
- `goal/step/action/serializer/Reader.cs:155-157`, the guard at the second reading door. A signed message is still refused without it (run), so it matters only for content read with no signature. A test is worth adding beside the coming fix.
- `variable/code/Hop.cs:174`, `parent.Type?.View == null`. By reading it only covers writes below a run, which land nowhere today.
- `type/property/this.cs:249`, the view gate on an added member's properties. One try from a step (`set %name.lang% = %other%`) carries no note to the entry; I found no way to reach it.

### Older than the branch (by reading: `Landed` is unchanged here)
A `!` note on a part is dropped silently: `set %box.form!note% = "mine"` says ok, and `%box.form!note%` isn't there. Same for a run's variables. The write lands on the row's copy. For the backlog.

**If it is fixed, try 2 becomes reachable:** `Hop.IsAbout` looks at `parent` and at the innermost holder (`written`), not at what lies between. A run between a signed list and the noted variable would then keep a signature that no longer matches.

## Mutations (reverted, nothing committed)
Suites: encrypting, sensitive*, signing, SignedSnapshotTests, JustReadSignatureTests, PlangAnswersFirstTests, RequestActionTests, all of Wire, APathChangeTests.

| mutated | red |
|---|---|
| `View.Properties` default shows all | 26 |
| data reader reads `properties` everywhere | 15 |
| `Hop.IsAbout`: both the Store and view conditions gone | 10 |
| `code/this.cs`: always `Changed()` | 9 |
| `look.EndRecord` walks all properties | 1 |
| `signature._view` never set | 2 |
| `identity.cs` back to `IsRow` | 1 |
| closed record not marked closed | 2 |
| `Opened` drops the outer properties | 1 |
| action reader guard | 0 |
| `parent.Type?.View` alone | 0 |
| added member's gate | 0 (by reading of the combined run, and a probe) |

The unmutated baseline: all Modules, Wire and Runtime green but the known root red (`ATeachingFileThatCantBeRead_...`).

## Other passes
No new shape smell in the diff beyond 12. `View` gains an internal virtual `Properties`, the twin of `Name`; the public surface moves only by `Data.Properties` losing `[Out]`, which is decision 60.

## Bench, request, A B A B (base 23cc8140c)
Root KB: 3197, 3192, 3191, 3203. Child KB: 174, 174, 174, 172. Held flat. In band.
