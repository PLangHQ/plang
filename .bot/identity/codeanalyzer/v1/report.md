# codeanalyzer — identity stage 1 (787ca56b3 vs 6645fc18c; tip 00b394c12)

Verdict: **FAIL → coder.** Two plang tests went red and the stage's plang proof is unbuilt; the rest are structural findings.

Checked: every touched `PLang/` file read whole; each stage 1 verdict walked (see "Verdicts"). `./dev.sh build` ok; `./dev.sh test --force`: only the baseline failure (`ATeachingFileThatCantBeRead…`); `plang --test` (the bench's ptest): 313 pass, **2 fail**, 1 stale (baseline 0 fail).

## Blocking

10. **Two plang tests are red.** `test/module/test/report/TestReportMasksSensitiveVariables.test.goal` and `…Junit.test.goal` assert the report `contains 'privateKey'` and `'****'`. The Identity no longer has that member, so the diagnostic face writes `{name, publicKey, created}` and both fail (baseline: 0 fail). Per decision 69 the right test is the opposite: the report holds `publicKey` and never the key. The C# twin (`SensitivePropertyFilterTests`) was migrated; the plang one was missed. Rewrite the fixture/asserts; the `.pr` is rebuilt by the builder, never hand-edited.
11. **The stage's plang proof is stale.** `test/plan/identity/app/variable/system/IdentityIsMyIdentityLocally.test.goal` has no `.pr` (coder: no decider key); `plang --test` reports it `[Stale]`. Build it before the stage counts as done. The C# pins stand in meanwhile.

## Findings, numbered by pattern (none below is blocking unless said)

**Patterns 2/8 — a type per kind, decided at birth**
1. **The selected identity is a fork inside `Identity`** (`identity.cs`: `_actor`, `_stored`, `Stored => _actor == null ? this : …`, read by `Name`, `PublicKey`, `Created`, `Key`, `Load`). One sealed class is two kinds, a real identity and the app's selected proxy, and four members branch on `_actor == null`. Every real identity also carries two dead fields. Root fix: the selected one is its own type, born by the role (a subclass overriding the members, or its own type); the real `Identity` loses `_actor`/`_stored`/`Load`. Strongly recommended before stage 2 builds on it.

**Pattern 11 — the first asker loads it**
2. **Sync-over-async inside property getters.** `Loaded()` runs `code.Default(...).GetAwaiter().GetResult()` from `Name`/`PublicKey`/`Created`/`ToString`, so a serializer walk or dump of an unloaded `%MyIdentity%` can make the identity (create, sign a row, write sqlite) and throw `AppException` from a getter. Throwing from a getter is allowed (no Data return), but a dump should not trigger a make. Pin that Out/Debug writes load nothing unasked, or write the unloaded one by its type. No deadlock found: `Change` is reentrant through `AsyncLocal`, and `Create` asking `Default` first is what keeps its stale `now` from being written over (5).
3. **The identity holds its actor (coder's OPEN 3); the plan has each door take the asker's context.** For the System that works (one actor). For a sub app it does not: `Default()` returns the maker's wrapper (`origin.Identity`), `Stored` unwraps it, so the sub's selected identity has the maker's public key but `Key(context)` asks the *sub's* key row and answers `NoPrivateKey`. A sub app made by an actor holding an identity cannot sign until stage 2. Put it in stage 2's tests. The rewritten `SubAppFullPass…D4_*` tests assert only `DoesNotContain(Key)` on `ToString()`, which is the public key, so they are vacuous.

**Pattern 12 — one question, one answer, on the element**
4. **Variable names written three-plus times (OPEN 9).** `system/this.cs`: seven fields, the 7-arm ternary in `this[name]`, the `All` list, plus the name string in each class. Before it was one table. Give each class `internal const string Name`; `this[name]` and the class's `base(Name, …)` both read it. Also `Contains(name)` now *makes* the system variable (`_system[name] is not null`); the old code asked "without making it" on purpose. Ask the name, not the variable.
5. **A first `create` on a fresh app also makes `default` (OPEN 8).** Right (see 2), but a user who runs `create(Name="alice", Default=true)` first now holds two identities. Say so in `identity.create`'s notes. Not blocking.
6. **IsOwn ×2 ask the two lists separately** (`Identity.Contains(...) || Archived.Contains(...)`), and the list's `Contains` answers in-use only (resume needs that). One question, two spellings: give the list one named member for "the app's, in use or archived" and let resume keep `Contains`. The list built per `List(context)` call (OPEN 5) is fine: a view over the two stored lists, nothing stored twice.

**Value answers equality**
7. `Default.cs`: `inUse[0] == identity`, `rows[0] == row`, `rows.Remove(row)` compare by reference though Identity now orders by key. It works only because the lists hand back the same instances. Use the identity's own compare.

**Failure window**
8. **`Default` stores the rows, then keeps the key** (`Create` does the reverse). A failed `Keep`, or a crash between, leaves a default row with no key row; the next run answers it as the default and every sign answers `NoPrivateKey` for good. Keep first, then store: `Make` already holds the key in memory for the signing.

**Raw hand-off**
9. `Context.App.actor.list.System.Identity!` at three sites (`signing/sign.cs`, `this.Snapshot.cs`, `wire/kind/plang/this.cs`), each with `!`. Plan-conformant (40); low. One owner member that signs as the System would drop the three `!`.

**Root-cause smells (4.5):** none. `User.Identity = System.Identity` in `Executor.cs` and `test/list/this.cs` is the plan's stated interim.

## Verdicts (start.md stage 1)
- `Order`, rank 120, `Made`/`IsDefault`/`IsArchived`/`Public()` gone, reader flags gone, key no written member (the test pins four views): **done**.
- `List`/`Default`/`Key`, no `Async` names, `LoadAll`/`Current`/`GetOrCreateDefaultAsync` gone: **done**.
- Class per system variable, `%Identity%` with no fallback: **done** (4).
- `DefaultIdentity` gone, role answers, `Identity` stays: **done** (1).
- Both `IsOwn`s and resume through the list's `Contains`: **done** (6). The resume comment "a sub app's is who made it, stored nowhere of its own" remains: stage 2, as the plan names.
- `Sign(action, identity)`, `Verify`, primitives private: **done**.
- Locked core: no unlisted addition. New module-owned `identity.key.setting` (an edge type; golden re-pinned). `Consent` lost its `verb` parameter early (stage 4's), and the fake `Request(…Verb.write)` is still there: stage 4.
- Red without the stage: I did not run deletion mutations. The `IdentityAnswersForItselfTests` pins read as discriminating (key in no view, archived owns rows but not snapshots).

## Nits
`Identity?Find(` and `,global::` missing spaces (`Default.cs`); `Identity.Create` has both `text` and `string` arms; Rename mixes Ordinal and OrdinalIgnoreCase; the seven printf-written variable files read clean, one class each.

## Bench
`BENCH_SKIP="build sweep"`, load peaked at 3.80 (over 3, so read loosely). No row exists at the parent; the latest row is 2026-10-30.
- sub birth 0.16 ms / 54 KB; root birth 21.97 ms / 2188 KB
- sub request 1.08 ms / 237 KB; root request 24.60 ms / 3601 KB
- held 2.0 MB, flat across 0/1k/2k/3k for both

Bytes equal the last recorded rows (54 / 2194 / 246 / 3647). The ms sit above them (load, a seven-week-old record, a different machine state) and nothing grows with the request count. No finding. The run appended a row to `record.md`; I reverted it, tree clean.
