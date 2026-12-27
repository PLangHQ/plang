# permission-gate — coder

**Version:** v1

## What this is

An app can't open the permission gate for itself. An event may see the question, ask for a permission, have the check tried
again, and refuse; it never turns a no into a yes. Around that: a listing names what it left out, a permission lasts for the
run unless the step says longer, a question that waits is never read as a yes, and only a path reaches the disk.

## What was done

All five stages of `architect/plan/start.md`; decisions in `architect/summary.md`.

| Stage | Commits |
|---|---|
| 1, the gate | 7d593e80c, c7948d280 |
| 2, the listing | c237d2cd5, 27c390af6, 795ec871e |
| 3, how long a permission lasts | 744bda5b8 |
| 4, waiting questions, links | f44dd48d9, c91657530 |
| 4 and 5, making room, `WriteBytes(overwrite)` | c8681f235, ca77dae69 |
| 5, the goal list and the schema's refusal | fb84f4ef8 |
| 5, only the path reaches the disk | f747b55e8 |

The shape of stage 5: the filesystem's methods are `protected internal`, and PLNG007 (`PLang.Generators/Diagnostics/Plng007.cs`)
fails the build on a use of one outside `PLang/app/type/item/path/`. `%!app.filesystem.folder%` is a path
(`path/file/folder/this.cs`) whose `list` is the path's own listing, asked for folders.

## Code example

```csharp
// before: a module asked the disk, which asks nobody
if (!context.Filesystem.IsFolder(folder)) return …;

// now: it asks the path, and hands back a refusal or a waiting question whole
var stat = await folder.Stat(context);
if (!stat.Success || stat.Exits) return stat;
if ((await stat.Value())!.IsFile != false) return …;
```

## What is left

- The builder: `.pr` files for the stale plang tests of this plan (row 40's `app/filesystem/folder/`, the moves in
  `module/file/move/`).
- The codeanalyzer's review of the whole branch.
- Docs: `file.list`'s teaching with `%files!skipped%` (a teaching edit: fixtures re-run), `filesystem-permission.md`,
  `docs/modules/permission.md`, and PLNG007 beside PLNG002 in `Documentation/v0.2/bans.md`.

Seen and left alone: `ui/code/Fluid.cs` and `item/image/this.cs` read a waiting question as empty content; a path's truth
reads one by its own truth (backlog); a refused last move of a download leaves its `.part`; a folder moved across devices
fails after the target was cleared; the build's overlay drops links on a move; a pack to a path that holds an archive
empties it before what is packed is asked about.
