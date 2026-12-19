# identity — coder summary

**Version:** v12, stage 4: access by the app tree (decisions 9–11, 16–20, 55–59, 71–73, 114, 117, 118, 121).

## What this is
Before, the path gate asked the acting actor "y/n/a" and kept grants per actor, with standing grants per role. Now access follows the app:
- **Own folder:** an app needs no access in its own folder (stores excepted), for every verb; the os folder too when it is inside.
- **The os folder elsewhere:** read and execute only.
- **Anywhere else:** the gate asks `access.check` (composed) and returns its answer whole: ok, or `PermissionDenied` naming the path and the verb.
- **Nobody is asked.**

An access counts only when the app the path is in signed it (`App(path)`, the nearest app up to the root).

## What was done
- **Access module** `PLang/app/module/access/`:
  - The `access` type, with kinds `exact` and `glob` decided at birth, each `View => Store` (its signature is a stored one, so it reads back with no window).
  - `give access` signs it with the giver's key and holds the path's Spot.
  - `access.check` goes to the provider `IAccess`/`Default` (`Check`, `Keep`).
- **Storage (118, 121):**
  - Each access is its own row in `app.store`: the giver's signed Data as sent, never signed again.
  - Tables are `access.exact` and `access.glob`; on disk `accessexact`, `accessglob`.
  - The key is `<verb>!<path.Absolute>`: one row per verb, so read then write both count.
  - The check gets the exact row by key and walks the globs. A row that doesn't verify, isn't signed by the path's app, or doesn't cover the path is skipped.
  - A session access is refused (`SessionAccessNotSaved`) until stage 5.
  - The access setting class is gone.
- **Store (121):**
  - `GetAll` answers each row as it was saved (`store/sqlite/this.cs`). An unreadable row is its error, named by its key.
  - Each actor's settings have their own table, `setting.<actor>` (`setting.system`, `setting.user`; on disk `settingsystem`, `settinguser`), keyed by the setting's path, which is the row's own name.
  - `actor.Row` and `actor.Address` are gone.
  - Settings in the old `settings` table are not read (no migration).
- **Demolition:**
  - The actor's grants, standing grants and setting are gone.
  - So are the core `type/item/permission` and path's `Question`/`Request`/`Keep`.
  - `PermissionDenied` is `(path, verb)` or `(question)`.
- **Terminal:** its own type, `module/terminal/type/permission` `{path, verbs}`.
- **Decision 117:** `path/verb.cs`.
- **The 115 serializer work is dropped:** nothing in the locked serializer changed.
- **Golden re-pinned:** `surface_golden.txt` and `pick_golden.json`.
- **Teaching:**
  - `os/system/modules/access/*.md`;
  - `os/system/type/{access,verb}`;
  - the terminal permission's description.
- **Tests:**
  - about 30 C# files rewritten onto `PLang.Tests/Shared/Giving.cs` (`Give`, `Given`, `Keep`, `GivePrograms`);
  - the consent, standing and grant probes deleted, along with `test/app/permission/`;
  - new: `AccessCheckTests` (9), `OsFolderTests` (2), `AnUnreadableSettingRowIsNamedLoudlyTests`;
  - three Stage 4 plang goals in `test/plan/identity/`.

## Review fixes (codeanalyzer v36 + architect's rulings, `.bot/identity/architect/reviews/stage4-architect.md`)
- **Stores pins:** `PermissionTests/StoresTests.cs`. A stores place with no access is PermissionDenied when named exactly, through `..`, as `.DATA`, or through a link; plang's own store still opens its file. Granting the stores stays open (decision 71).
- **Table names:** the sqlite store keeps a table's name as given, quoted with any quote inside doubled (`store/sqlite/this.cs`, `table.Sql`). An empty name is refused (`TableNameEmpty`); no caller used `default_table`. SQLite still folds the case of ASCII letters in a name.
- **`actor.Permission`** is made by its first asker; its doc names build as the only caller.
- **`access.Create`** reads the identity through `Identity.Create` and each verb as `choice<path.verb>`. An unknown verb or a missing field refuses the access. The path is still read as the place it was written: path has no form that reads back the same in another app, which goes with the parked `access.Key` proposal.

## State
- C# green except `ATeachingFileThatCantBeRead…`, which was red in the baseline.
- plang: no regression against the baseline. The three new Stage 4 goals are not built yet: the decider key was in the old settings table, and the builder bot re-saves it.

## Next
1. Once the decider key is back, build the three Stage 4 goals, read their `.pr` files, and run `plang --test`.
2. Stage 5: `request access`, `NoAccess.goal`, `HandleNoAccess`, and the session accesses' home.

## Code example
```csharp
// module/access/code/Default.cs — the check: the exact row by its key, then every glob
var exact = await store.Get<Access>(exact.Rows, Access.Key(place, asked.Value));
var globs = await store.GetAll<Access>(glob.Rows);
global::app.data.@this[] rows = [exact, .. (await globs.Value())!.Items(context)];
return await new access.type.list(rows, type).Check(place, asked.Value, context);
```
