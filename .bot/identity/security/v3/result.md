# identity — security v3 (identity-check 499b71b86: decisions 202 and 203)

**Verdict: PASS**, v2's stands with `identity-check` merged.

- **202** (a step's `check permission` in the app's own and the os folder): the gate never hands `Check` a place that stands, so the new branch is a step's alone. A link into the stores answers StoreDenied and a looping one LinkLoop; a move onto or from an outside link leading in is still refused.
- **203** (`resume` asks the signature's end): right. A callback resumed after its window is refused, which is what its end means.
- A refusal nobody is asked for now says why, to the refused app only. The public-key identity is made through `Identity.Create`.

Ran: CheckOwnFolderTests 13, PermissionCheckTests 54, HandlePermissionDeniedTests 40, PermissionRequestTests 4, PermissionDeniedEventTests 8, StoreDeniedTests 17, UrlRequestTests 23, PermissionTests 26, LinkedStoresTests 11, ResumeTests 3, ResumeInAnAppTests 9, GoalResumeTests 6, SnapshotResumeTests 5, SignedSnapshotTests 21: none red. The full gate and `plang --test` not run by me.

Left as it is: a step's check of a link outside the app that leads into its own folder is refused and may ask, though a read through it needs nothing. It only asks too much.
