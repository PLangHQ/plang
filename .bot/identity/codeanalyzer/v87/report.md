# v87 — b5a6c7999 (merge 431b880ab), decision 175: an app's stores are never given and never asked

Verdict: **FAIL (NEEDS WORK).** Next: coder. Security review, highest bar. Probes were throwaway C# (deleted); mutations announced and reverted; `git status` clean.

## Findings

### 1. HIGH — the os folder's own `.data` is readable by any actor (`this.Authorize.cs:57-59`)
`Standing` returns true for the os folder at read/execute: ``IsUnder(root) && !IsStore || IsUnder(os) && verb is read or execute``. The os clause has no `!IsStore`, and `Standing` is asked before the new door (`:35` then `:39`), so the door never sees it.
Probe (app at a temp root, os = `/workspace/plang/os`): `P(os/.data/x).Authorize(read)` → **OK**; write and delete → PermissionDenied. `os/.data/setting/data.sqlite` exists in a real checkout (the os app's own store). So the decision's claim "any app's, whatever app asks" does not hold for the os app's stores: any actor, any app, reads them, and no handler is asked. Same before the commit, so not a regression, but this commit says it closes the class and a pin says "any app's".
Fix: one term, `&& !IsStore` on the os clause (the store kind keeps its own `IsUnder(filesystem.store)`). Pin: read of `<os>/.data/…` is StoreDenied.

### 2. MEDIUM, regression — an app under a `.data` ancestor is locked out of its own files
`IsStore` is any `.data` part of the *absolute* path (`file/this.cs:80-82`). An app rooted at `…/.data/proj` fails `Standing`'s `IsUnder(root) && !IsStore` for every file: probe, `Authorize(read)` of `<root>/a.txt` → **PermissionDenied**. The old check was containment in the app's own stores folder, which had no such case. A checkout under `~/.data/` or a CI path named `.data` breaks the app (it cannot read its own `Start.goal`). The name check cannot tell the app's ancestors from the app's stores.
Fix shape (the coder's to choose): a part counts only below an app's root — the asker's root, its maker's, a sub app's; the ancestors above the asker's own root are none's stores.

### 3. MEDIUM — mutation 3 survives: the case-blind rule has no pin
`IsStore` made `StringComparer.Ordinal` → `StoreDeniedTests` 7/7 and `PermissionCheckTests` 30/30 green. The decision names case ("`.DATA` is `.data` on a case-blind disk"); no test uses a differently-cased part. (On Linux `.DATA` is another folder, so the rule over-refuses there, the safe way.) Pin: `…/.DATA/setting/data.sqlite` read is StoreDenied.

### 4. LOW — routes reasoned from code, not run
- **terminal**: `Sandbox` builds Landlock rules from granted folders and has no store exclusion; a program held to the app's folder covers `.data` under it. An unsandboxed program has the OS's rights anyway. Not run (Landlock).
- **Windows**: a name check is blind to 8.3 short names (`DATA~1`), a trailing dot (`.data.`), and alternate streams. The old containment check was the same string-prefix; not a regression. Not testable on this machine.
- `IsStore` splits `Absolute` on every call and `Authorize` asks it twice (Standing, then the door): two allocations per path verb. A nit.

## Attacks that held (probe, as a user actor, real verbs, `StoreDenied`/PermissionDenied each)
symlink to `.data` (read, write, list; and a file symlink into it), `.DATA`, `sub/../.data`, a sub app's store, Stat and Exists of a store place, recursive Delete of a parent holding a sub app's `.data` (store survives), CopyTo of a parent (no `.data` in the copy), MoveTo of a parent (refused), MoveTo/CopyTo of `.data` itself, `**` listing (stores left out), `permission.give` of a store place, a stored give over the app folder (door refuses the store part), a give run for a store place with a holder saying yes (never asked), an os goal naming a store place (`named: true`, refused). Plang's own store opens: `SameRootSubAppProbeTests` 5/5, `SubAppFullPassProbeTests` 21/21 green. A step cannot make a store-kind path: `filesystem.store` is internal and the kind is only born there and by `At` from it; its `Standing` asks containment, not kind.

## Mutations (announced, reverted)
1. drop the door (`Authorize.cs:39`): `StoreDeniedTests` 5 of 7 red.
2. drop the give refusal (`give.cs:48`): 1 of 7 red (`AGive_OfAPlaceInTheStores_IsRefused`).
3. `IsStore` case-sensitive: 0 red (finding 3).
Not mutated: `Default.Keep`'s refusal.

## Sweep
`./dev.sh test --force` under load ~10: Modules red 4, Runtime red 3. Re-run alone: `SystemEventsTests` 3 red and `PermissionRequestTests` 2 red — the same 5 are red on the parent (`6aa264fbf`), so not from this commit (the os handler's `return it`); `IdentityHandlerTests` green alone (load); the known Modules red `ATeachingFileThatCantBeRead…`.

## Patterns
One member on the path answers the question (12): fine, `IsStore` is one virtual. The refusal is one subclass with its own `Request`, no `is` in the request. Return early: the door and the two refusals are guards.
