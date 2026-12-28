# permission-gate — docs v1

## CHANGELOG

- An app's events can no longer open the permission gate. What opens a place is the permission module's own answer, asked with no event around it.
- The place the gate allowed is the place touched: a link moved afterwards stops the step with `PlaceMoved` (403). Linux only.
- A recursive listing goes through links to folders, each folder once, and goes on past a folder it can't read; `%files!skipped%` names what was left out.
- A permission lasts for the run unless the step says a length of time or `for good`.
- A move with `overwrite` asks `delete` for what it takes away. A copy or move from a URL onto a file that is there needs `overwrite`.
- Only the path reaches the disk (build errors PLNG007 and PLNG008). `%!app.filesystem.folder.list%` lists the app's folders.

## Where it is written

`Documentation/v0.2/{filesystem-permission,bans,app-tree,module-reference-generation}.md`, `docs/modules/permission.md`, `doc/files-and-permissions.md`, `doc/contributor/rules.md`, `doc/decisions/system-io-through-path-verbs.md`, `os/system/modules/file/module.guide.md`, the generated `file`, `condition` and `loop` pages, `CLAUDE.md`.

## One claim that differs from the brief

A `save` does not replace the file whole. It writes into the file that is there (`app.channel.type.file` → the byte write), so the owner and hard links stay; run with a hard-linked file, the link held the new content. Only streamed writes are made beside and moved in: a download, an archive packed to a file, an unpacked file. The pages say that. The mounted-file case is read in the code, not run.

## Checks

- `ModulePageTests` 7 of 8 after re-pinning the `file` golden. `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` fails here: it takes read permission off a file, and this container runs as root.
- `PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests` pass.
- XML comments on new public members are not checked.
