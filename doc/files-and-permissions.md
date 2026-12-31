# Files and permissions

For someone deciding whether to trust PLang. The question this page answers: what may a program read and write on my machine, and when am I asked?

The rules in one line: each app is free in its own folder, and everywhere else it needs a permission from the app that holds the place. The steps and the answers are on the [permission module](../docs/modules/permission.md) page.

## Inside the app's folder

A program reads, writes, deletes and runs anything inside its own folder, the app's root. In a goal, `/` is that folder. Nothing asks.

That includes an app inside the folder. An app may write into a sub app's folder and start it, so it can act through that app. Do not run an app from a folder that holds your home folder or plang itself: it may do anything there, and change plang's `os/` folder and `plang.dll`.

The folder that ships with plang (`os/`) can be read and run by every app.

## What a save writes

Plain bytes land as they are, whatever the file is called: a file read `as binary` and saved to `copy.txt` holds the same bytes. A typed value is written in the format of the file's name. A secret the step names is written as its characters ([secrets](secrets.md)).

## Adding to a file

`save` replaces what a file holds; `append` adds at its end and makes the file when it isn't there.

A step adds to a file when it names one (a file name, a path, or the word file) or when the goal shows that the variable is a path. `add %x% to %y%` with any other variable adds to a [list](../docs/modules/list.md#add).

```plang
- append "started" to 'app.log'
- append line "done" to 'app.log'
- append %order% to 'orders.jsonl'
```

`append` adds exactly what is given, with no line break of its own: two of the first step give `startedstarted`. Say `append line` for a line break after it, or say what goes before or after (`with " - " before it`). A `.jsonl` file gets a line for each value by itself. `append` to a `.json` file adds to the list in it, so the file stays valid JSON.

```plang
- append %order% to 'orders.json'
- read 'orders.json', write to %orders%
```

| The file before | After appending `{"id":2}` |
|---|---|
| isn't there, or is empty | `[{"id":2}]` |
| `{"id":1}` | `[{"id":1},{"id":2}]` |
| `[{"id":1}]` | `[{"id":1},{"id":2}]` |

A list appended adds its rows. A step that read the one order still works on the list, since `%orders.id%` on a list is its first row's. A file that isn't valid JSON is an error (`NotAppended`) and is left alone; of a file that is a list, only how it begins and ends is looked at. What goes before and after the value must leave it one JSON value: a line break does, a dash or a comma is the same error.

Steps that append to one file at the same moment all land, in `.json` and in any other file, within one running program, and a `read` at the same moment gets the whole list, from before or after the append. An append that breaks halfway leaves the file as it was, except in a power cut.

## A value kept as it was

A value saved in a `.plang` file comes back as the value it was: a number as a number, a date as a date, a table with its columns. A file you have read is opened first, so what is kept is its content and not a reference to the file.

```plang
- read file 'order.json', write to %order%
- save %order% to 'kept.plang'
```

`kept.plang` holds a `dict`. Saved under a name of the file's own format (`save %order% to 'orders2.json'`), its bytes are written as they are. A csv file, once opened, is a `table`.

To keep rows you search and change, use a [database](databases.md).

## The app's stores

`.data/` holds an app's settings, stored permissions and identities, its private key among them, and the databases plang keeps for it (`.data/.db/`). A step's file actions are refused there with `PermissionDenied`, for any app's `.data`, and nobody is asked. An app reaches its own stores through the steps that keep things. A listing and a `pack` of a folder leave the stores out.

`.data` can't be a link; to keep an app's data elsewhere, link the whole app folder. No app can sit in a folder named `.data`.

## Outside the app's folder

A path that starts with `//` is the machine's own root: `//etc/hostname` is `/etc/hostname`. When a step touches a place outside the app and the app has no permission for it, plang first asks the app that holds the place, which asks you. The step is refused only on a no:

```
Allow an app to read "//data/photo.jpg"? The app in "//apps/photos" asks for it. y: for this run, a: always, n: no, or say for how long
```

`y` lasts for the run, `a` is stored, `n` refuses, and a length in words is shown back to you and given only on your `y`. With nobody to answer, nothing is given. A permission is for the one place and verb asked. A stored one is signed with the holding app's key and lives in the asking app's `.data`; no step revokes it.

A yes to a folder covers what it holds for a step that takes the folder whole (a copy, a move, a delete, a `pack`, a recursive listing). A move with `overwrite` onto a folder deletes what was there, so it asks for that as a delete.

An app's own goals and events run around the asking, and can refuse, but none of them can turn a no into a yes ([what an app's events can do](../docs/modules/permission.md)).

On Linux a link that is moved after you said yes doesn't lead the step somewhere else: it stops with `PlaceMoved`. On Windows and macOS this isn't looked for.

## What plang's file rules do not cover

The rules hold for plang's own steps.

- **A program or DLL an app ships runs as you.** An app runs a program or loads a DLL from its own folder with no question, and that code can read and write whatever your user account can, every app's `.data` included.
- **A program plang holds to a folder reads the `.data` in it too.** A terminal program limited to a folder is not limited around the stores inside that folder.
- **On Windows, do not unpack plang where every user can write** (a folder made directly in `C:\`). Whoever can write plang's files decides what they do.

See [code from elsewhere](code-from-elsewhere.md).
