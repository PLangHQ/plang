# Databases

For someone writing a program. The question this page answers: can my goal use a database?

This runtime has no database module. `PLang/app/module/` holds these modules: archive, assert, browser, build, cache, callback, channel, code, condition, crypto, debug, error, file, goal, http, identity, list, llm, loop, math, module, on, output, permission, screen, setting, signing, snapshot, task, terminal, test, timer, ui, variable, window. There is no `db`. The folder `os/system/modules/db/` holds only `Builder/llm`, which belongs to the builder.

A program keeps data in files with the [file module](../os/system/modules/file/start.md), and keeps its own configuration with `save` on a setting (`os/system/modules/setting/save.description.md`).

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

A value saved in a `.plang` file comes back as the value it was: a number as a number, a date as a date, a table with its columns. A file you have read is opened first, so what is kept is its content and not a reference to the file.

```plang
- read file 'order.json', write to %order%
- save %order% to 'kept.plang'
```

`kept.plang` holds a `dict`. Saved under a name of the file's own format (`save %order% to 'orders2.json'`), its bytes are written as they are. A csv file, once opened, is a `table`.

PLang itself keeps an app's settings in a SQLite file, `.data/setting/data.sqlite`, in the app's folder. That file is PLang's own, for settings. Whether a goal can query it was not tried.

A step such as `select * from users` was not tried either. This page claims only that no database module exists, so there is no action written for it.
