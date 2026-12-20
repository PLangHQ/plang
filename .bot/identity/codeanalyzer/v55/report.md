# codeanalyzer v55 — bfe5ecd87 (merged c4086d3e2): the identity answers typed, each signer opens it with `Use`

Verdict: **PASS**, one test gap. Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 325/324/0/0/1 skipped. Bench not run (load 12–13).

## Security — can a value meant to be signed go out unsigned?
`Use` (`data/this.cs:831`): a failed ask returns itself (error), an exit returns itself, a null value → `ValueRequired` (400); only a real `Identity` reaches `Sign`. Per caller:
- `sign` action: returns `Use`'s answer directly — an error, never a success without a layer.
- `give`: same, returned whole.
- setting save: `Signed()` result → `if (signed.Signature == null) return signed` (kept from before); the one fork is `setting.Signer(_context) is { } signer` (its own signer) else the app's — both end in `Sign`.
- snapshot: `!signed.Success` → its error, `Signature == null` → `SignerGaveNoSignature`. Two guards, both still there.
- plang sign-if-missing: `signed.Signature == null → return signed`. Announced mutation: guard replaced by `signed = data` (go out unsigned) → `AFailedSign_IsTheWritesError_NothingIsWritten` **red**; reverted. So the wire's guard is pinned.
- The old hole is closed: the `is not Identity → return asked` returned the ask's *success* (a user role's `Null()`); the `user` role's typed `Ok<Identity>(null!)` now meets `Use` → `ValueRequired`. Only `System` is asked by these callers; `user` can't sign.
Remaining: `Default.cs:29/32/107` (permission) and the `%!identity%` variables read the typed Data as before (no signing).

## Patterns
- **Test gap (deletion test):** the commit touches no test. Nothing pins "an ask that answers no identity is `ValueRequired`" for `sign`/`give`/snapshot: with the fixture identity code answering a null Default, `sign` would be the cheap pin (one test, `ValueRequired`, nothing signed). Mutate-red only covers the wire.
- **`Use` + `Sign` shape repeats at five sites** (`.Use(identity => identity.Sign(...))` after `System.Identity(context)`), now 2 lines each instead of 3 — the v54 door (`System.Sign(...)`) is still a missing member; the typing was done, the one door was not. Finding stays, smaller: five sites ask the same question.
- 2. `identity.Sign`'s comment: states what is (each run's Data is its own, `type/property/this.cs:278-280`); no history. The claim holds only while `Settle` answers the step's own Data per run — and with 148 (a value is a value) coming, that note should say it holds *because* a write copies.
- `Ok<Identity>(null!)` in `user.cs`: a null-forgiving construct to say "no identity"; `Use` then reads it as "has no value". Fine, but an explicit `Null<Identity>()` would say it (nit).

PASS → tester. 148 (its own commit) and K2/K3 next; the 147 drop and 148 copy are the changes my v54 probe paths should be re-run against.
