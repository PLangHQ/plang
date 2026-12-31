# coder v10: result

Commit: `b4d32e67c`.

- **Finding 1:** `goal.isThisSites` (protocol and origin) is asked by `Element.isPlangs` and `Message.#send`. A `blob:` link stays the browser's. `call()` of `data:`, `blob:` and another site is still refused before signing. Test: a `made` row in `WhatIsTheBrowsers_StaysTheBrowsers`, red on the old scripts (`plain,made`).
- **Finding 2:** `Signature.under` is removed. `ASignatureOverAnother_...` keeps the value and the written-as-it-came check.
- **The nit:** `Element.closest`.

New name: `Goal.isThisSites`. Smells checked on the diff: second answer, creative name, runtime code for tests: none left.

## Gate
`./dev.sh full` on `b4d32e67c` (planghost), once:

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 894 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang tests | 601 | 0 | 1 |

The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.
