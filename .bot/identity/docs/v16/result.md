# identity — docs v16 result

## CHANGELOG (the repo has no changelog file)

- Each app has its own key; only the System signs; `%Identity%` is the asker's (empty at the console), `%MyIdentity%` the app's.
- Access to files follows the app, not the actor. Outside its folder an app needs a permission signed by the app the place is in; the holder asks the user (`y`, `a`, `n`, or a length of time). The `permission` module: `check`, `give`, `request`.
- A message whose signature names no end is good for 5 minutes; a `.plang` file with none is good until deleted (decision 205).
- Command line: a module's setting is `--module.<name>.setting.<option>`; tests are chosen with `--test.list=`.
- A value never changes; `%x!signature.identity%` says who signed.
- No old `.data` is read: delete stores written before.

## Run and read

Run: `CheckOwnFolderTests` 13, `HandlePermissionDeniedTests` 40, `StoreDeniedTests` 17, `PermissionDeniedEventTests` 8, `PermissionRequestTests` 4, `SignedSnapshotTests` 22, `StartTests` 60 (all green, before 205's code); `plang --test.list=module/math`; the command-line refusals in an empty folder. The full gate was not run.

Read only: most claims in the developer docs; the y/a/n question was not typed at a terminal; decision 205 was documented from the decision, its code not yet on the branch.

## Left

- `os/system/**/*.md` teaching edits: plang-builder.
- `OnStream` does nothing, `--debug=Start`'s message names no fix: in the backlog.
- Older developer docs have stale parts this branch didn't cause (`code-modules.md` ILlm section, `type-system.md`, `data-generic-design.md`).
