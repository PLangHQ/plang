# v12 — stage 4: access by the app tree (decisions 9–11, 16–20, 55–59, 71–73, 109, 114)

Contract: `.bot/identity/architect/plan/start.md` stage 4 + its demolition list; `expected.md` §4a–4d.

## Pushback raised before building
- `Standing` excludes the os folder from the app's own folder, so the builder's `pr.Save` of an os goal (the project root contains `os/`) is denied, and no access can open it. Proposed: own folder (stores excepted) is yes for every verb; the os folder elsewhere is read/execute. The gate waits for the answer.

## Commits (each gated)
1. **`path.Verb`** (72): `type/item/path/Verb.cs`; every `permission.Verb` reference moves. Mechanical.
2. **`App(path)`** (4a) on the app and its origin (actor origin asks its app; the code origin answers the root). The **stores' kind of path** (71): `path/file/store/this.cs`, the stores' folder lands as it, a path combined from it stays it, and its `Standing` answers yes. Plus `path.Glob` (59) and `Glob.Matches(path)`.
3. **The access module** (`module/access/`): the `access` type (abstract; `exact`, `glob` kinds decided at birth, each `Covers`); the access `list` (`Check`); the setting at `app.module.access.setting` (109); the provider `IAccess` + `Default` (`Check`, `List`); `access.check`; `give access` (signed through the composed `signing.sign`).
4. **The gate** (4c): `Authorize` = `Standing`, then named+AskedByOs, then the composed `access.check`'s answer, whole. `PermissionDenied(path, verb)` / `PermissionDenied(question)` (114, 73). Callers move (Operations, file ops' bundled ask, terminal, browser, screen, channel file, sqlite store through the stores' kind).
5. **Demolition**: actor permission's grants/standing/`Stand`/setting; the roles' `Stand`; the `permission` type; `Question`/`Request`/`Keep`; `Ask(question, context)` alone; `Refusal`'s text. The tests in the list, each rewritten or deleted (listed in the report).
6. **Tests**: start.goal's Stage4 behaviours, each red without the change; the golden re-pinned naming the decisions.
