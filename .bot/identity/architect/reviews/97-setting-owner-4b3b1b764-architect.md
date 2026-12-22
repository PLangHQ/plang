# 97's build (4b3b1b764): my read, before the codeanalyzer's

Read whole: `module/identity/setting/this.cs`, `module/identity/code/Default.cs:22-189`.

## Matches 97

- The setting answers: `Default` (get the first in use, set moves one to the front), `Get(name)`, `IsArchived`, and the changes on a copy, `Add`, `Archive`, `Unarchive`, `Rename`, each answering `error.@this?` (null when done, as `Consent` does). `Signer => Default`.
- `Default.cs`'s eight helpers and `Load` are gone; each action reads the setting, asks consent, and inside `Change` copies, changes, saves.
- Equality (the coder's choice 1): `Identity` overrides neither `Equals` nor `==` (`module/identity/type/identity.cs`, `type/item/this.cs`), so `Contains` and `!=` are both by reference and agree. Every action takes the identity from `next.Get` on the copy it changes, so it holds.

## Findings

1. **Late stamp** (an OBP violation, Ingi 2026-12-18): `Rename` clones and then sets the name (`setting/this.cs:83-84`, `renamed.Name = name`), the same shape 96 just removed from `%MyIdentity%`. The identity makes its renamed copy itself, born with the name. Was in the old `Default.cs:197-198`; boy scout. Blocking. **Withdrawn (Ingi): "cloning it then setting its name is the correct way… they are readonly basically, like immutable variable": a copy that changes itself before it is handed on, the setting's own shape.**
2. **Split lifecycle, what is left of it:** the five actions each still write the same steps inside `Change`: read the setting, `(setting.@this)now!.Copy()` (the cast six times), `next.Get(name)`, the change, `System.Setting.Save(next)`, `From(saved)` (`Default.cs:52-63, 85-94, 112-120, 140-149, 172-179`). Only the change differs. One door on the code could take the change and do the rest: the action hands it what to do to the copy. Not blocking; for the coder's view.
3. Nit: SetDefault's `ArchivedIdentity` answer is made in `Default.cs:128`, where the setting already answers `Missing` and `Duplicate`.

## The coder's choices

1. Reference equality: right (above).
2. `IsArchived`: a boolean question on the element, `IsX` exempt; it answers the idempotent paths once. Fine.
3. Archive's pre-consent check on a throwaway copy keeps the "default only by force" rule in one place. Fine, though a question answered by trying the change.

## Compared with the codeanalyzer's (v9, 6c904f8e9)

- **Only its, blocking:** the `Default` setter's NotFound throw has no test (cut to `value is null`, 69 identity tests stay green) and no production path reaches it. Pin it.
- **Both:** the five actions repeat load → copy (the cast 7×) → Get → change → save. Both say one door; sent as a fix.
- **Choice 1, mine was wrong:** I called reference equality right because it holds today. It is a second answer beside the identity's own (its key, `type/identity.cs:59-69`), against Ingi's rule that the value answers its own equality (backlog), and the old `At` asked `Compare`. A foreign instance with the same key would read "not in use". Sent: membership by the identity's equality, pinned.
- **Choice 3:** I called the throwaway copy fine; its point is better: a question answered by trying the change, pinned by accident through shared instances. Sent: the rule as the setting's question, asked before consent.
- **Names:** `Holding` → `Of`; its `Taken` for `Duplicate` not taken (a participle; `Duplicate` is a noun).
- **ObpScan** (Ingi asked it): NU1903 on `Microsoft.AspNetCore.WebUtilities 10.0.13` stops the workspace load. Root: the vulnerable package; sent to the coder as a bump, not NuGetAudit off.

## v10 (451ce7863): f2f694a63 (98), 22d2e422a, a0cb16e4a (99)

FAIL on two unpinned guards, both sent to the coder: `Change`'s "saves nothing when the lists are unchanged" (`Default.cs:265`, dropped if no path reaches it) and the rename birth's `Created`. Notes sent: the action head still repeated four times, and the sync changes through `Task.FromResult`; the setting's class summary to say its context-less members are right on a served setting. Boy scout from ObpScan: `CallGoal` (verb+noun), `Names` (plural), `Render` (167 lines). Checks that held: key equality once, the held identity placed, nothing writes the four members outside a birth, the rename birth copies every member, the package clean, ObpScan loads.

## 7817d05f9 (v10 fixes): my read of the coder's consent change, before the codeanalyzer's

The fold moved consent inside the one-at-a-time gate (after the change on the copy, before the save), so an as-asked or failed change asks no consent without a trial copy. Cost: an interactive y/n holds the gate, so every other identity change waits on one user's answer (in a server, one person's pending answer blocks all of them); Create makes a private key before consent and throws it away on a refusal.

Mine: a lock held across a human answer is the worse smell. The optimistic shape keeps the fold and moves consent out: outside the gate, the served setting → copy → change → failed or untouched → answer, else consent; inside, the setting now → copy → the change again → failed or untouched → answer, else save. The change runs on two copies (cheap: a copy is memberwise, a change makes new lists), and the second run catches what changed meanwhile. Create's outside step is its name check; its key is made inside, after consent. v9's objection to the trial copy was that it answered a question by trying a change and was pinned by accident through shared instances; with equality by key (98) the second half is gone, and the first is the change itself, the one place its rule lives.

## v11 (d8c354828) and v12 (603547087): 7817d05f9, 60e23c956 (100), f939eb889 (101)

v11 PASS with notes; its consent question was settled by decision 101 (no consent), so neither shape was built. v12 PASS: `Consent` and `ask` gone, nothing else refers to them, `AskAnswerTests` keeps its purpose with its read and copy cases, the as-asked pin holds by mutation.

The codeanalyzer's WATCH (the identity actions run for whichever actor reaches the step, a server's remote caller too, "until stage 4") is not a gap: a remote caller reaches only the steps the developer's goals hold, as with any other action (a file delete); stage 4's gate is about which code runs in the app, not about who triggers the app's own code. Notes left, not new: the four `Task.FromResult` sync changes in the by-name door; `Create` and `IIdentity.Default` share the make-key → `Add` tail.
