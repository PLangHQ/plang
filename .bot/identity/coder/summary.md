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

## Decisions 122–124: an access's path is a path, its text fixed at its birth
- **The form rule lives once, on the filesystem** (`path/file/filesystem/this.cs`, `Relative(file)`): `/x` under the root, `/system/x`, `/`, else `//x` (`c:/x` on Windows), never the bare OS string. `path.Relative(context)` asks it. The private constructor takes its answer. A landing (`Location`, `Spot`) is `filesystem.Land(path, last)`, so it is born in plang's form. The filesystem's own root, os and store land unformed, because the form is read from them.
- **A typed `//x` is the OS place** (123): Absolute `/x`, Raw `//x` (`file/this.cs` `Canonicalize`).
- **A path typed from its goal's folder is born from the app's root** (124): `own/x.txt` in `/goals` → `/goals/own/x.txt` (`file/this.cs` `Resolve`). A location typed from a root is kept as typed.
- **`give` keeps the path it is handed**, the place the asker's gate refused, born in the asker's view, and signs it unchanged; it no longer re-spots it. `access.Write` writes the path's own write and `Create` reads it through `path.Create`. The key is `<verb>!<path.Relative(context)>`.
- Tests: `Giving` and `AccessCheckTests.Path` hand `give` the receiver's view (`path.Relative(receiver)`), as stage 5's flow will. New pins: `AnAccessGivenKeptAndReloaded_IsTheSamePlace` (4 cases), `AMovedApp_KeepsItsAccessToItsOwnData`, `ARootAtTheFilesystemsRoot_GivesASubAppItsOsPrograms`, and `RelativeFormTests` (5). Old pins of the bare-string and typed-relative forms were moved, each naming its decision.

## Decisions 125 and 127: a step's path in its .pr is what the developer wrote
- A string token read from a row is a `wire.text` (`PLang/app/type/item/wire/text.cs`), a kind of wire decided at birth: `type.Make(…, text: true)` from `type.Read`'s string branch, and from its own `Declared`. Its `RawText` is the text unquoted, and the base wire's `StartsWith('"')` check is gone. In formal it writes the text as written (unless the writer opened it), so the formal writer never makes a path in its own context. A path is made when its step runs, under its goal.
- Surface, re-pinned under 127: `+ class app.type.item.wire.text`, `+ override RawText`, `+ protected override Write(formal.Writer)`, `- wire.this override RawText`.
- Pins: `FormalReaderTests.AStepsPath_IsKeptAsWritten_AndBornUnderItsGoalWhenItRuns`; `formal_bare.json` as pinned.
- The list case (`list<path> = ["a.txt"]`) is parked. It needs `Slice()` on `IReader`, a locked addition proposed to Ingi. Its pin `AListsPaths_AreKeptAsWritten_AndBornUnderTheirGoalWhenItRuns` is Skip, naming that proposal.
- Next: decision 126, a path owns its permission as a property of its Data. It is its own stage, after stage 4.

## State
- C# green except `ATeachingFileThatCantBeRead…`, which was red in the baseline.
- plang: 325 total, 324 pass, 0 fail.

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
