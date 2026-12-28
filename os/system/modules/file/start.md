# File Module
Read, write, append to, copy, move, delete, list, and check whether files exist through the configured filesystem abstraction. A file is one the step names (a file name or path, or the word file) or a variable the goal shows to be a path; adding to any other variable is not a file. A `%!x.setting%` is a setting, never a file: `save %!llm.setting%` saves a setting, which is the setting module.

## Paths can be URLs

The `Path` on every action in this module is polymorphic. Anything that looks like a URL is routed to the matching scheme handler; a bare path or `file://` goes to the local filesystem.

- read 'config.json', write to %config%
- read 'https://api.example.com/users.json', write to %users%
- read %source%, write to %content%

The last one works whether `%source%` holds a local path or a URL — the program doesn't care which. The registered schemes are `file://` (and bare paths) and `http(s)://`:

| Action | `file://` (local) | `http(s)://` |
|--------|-------------------|-------------|
| read | open and read | GET |
| save | write to disk | POST (the server decides; 405 surfaces as `MethodNotAllowed`) |
| exists | stat | HEAD (2xx means it exists) |
| delete | remove | DELETE |
| list | directory entries | server-defined, usually unsupported |
| copy / move | filesystem copy / rename | read the source, then write the destination |

**A URL needs permission like any place outside the app.** The first time the app reads `https://api.example.com/users.json`, plang asks you: `y` allows it for this run, `a` always, `n` refuses the step (`PermissionDenied`), or say for how long. For an HTTP URL the path is canonicalized first — scheme and host lowercased, the default port (80 for http, 443 for https) dropped, query parameters sorted by key — so `HTTPS://API.example.com/u.json?b=2&a=1` and `https://api.example.com/u.json?a=1&b=2` count as the same resource.

## Listing through folders and links

A recursive listing goes through a link to a folder as through any folder, and gives each folder's files once, however many links lead to it. A link that leads outside the app asks about the folder it leads to. A link that leads nowhere isn't listed.

The listing goes on past a folder it can't read, one you said no to, and a link that leads to a folder above the one listed. `%files!skipped%` names them, and is empty when every folder was listed. The folder the step names itself is an error when it can't be read.

```plang
- list files in //data recursive, write to %files%
- write out "not looked in: %files!skipped%"
```

A copy, a move, a delete and a `pack` take a link as the link.

## What a write does to the file that is there

`save`, `append` and `copy` write into the file, so it keeps its owner. A download, an archive packed to a file and each file an unpack takes out of an archive are written whole: a new file is made beside it and moved into its place once everything has arrived, and a failure leaves the old one. On Linux that new file belongs to the user plang runs as, other hard links to the old file keep the old content, and a single file mounted by itself into a container can't be replaced this way.

A `copy` or `move` from a URL onto a file that is there needs `overwrite`, as between files.

**Errors come back as data.** A non-2xx response is not an exception — it arrives the way a permission denial or a disk-full error does, and you handle it with `on error`. The status maps to an error key: 404 is `NotFound`, 405 is `MethodNotAllowed`, and a network failure is `NetworkError`. See the [http](http.md) module for the full mapping.

**When to use which.** `read %url%` is the shorthand for "GET this and give me the body." Reach for the [http](http.md) module (`- get %url%, write to %x%`) when you need to set the method, headers, or a request body — it exposes the full verb surface; this module is the one-liner.

## Examples

### Read, modify, save

```plang
Start
- read 'data.json', write to %data%
- set %data.processed% = true
- save %data% to file 'data.json'
- write out "processed: %data.processed%"
```

`data.json` was `{"name": "orders", "processed": false}`. Printed `processed: true`; the file is now `{"name":"orders","processed":true}`.

### Copy with backup

```plang
Start
- copy 'config.json' to 'config.backup.json', overwrite
- set %newConfig% = {"version": 2}
- save %newConfig% to file 'config.json'
- read 'config.backup.json', write to %old%
- write out "backup is version %old.version%, config is now version %newConfig.version%"
```

`config.json` was `{"version": 1}`. Printed `backup is version 1, config is now version 2`.

### List and process files

```plang
Start
- list files in 'inbox' matching "*.csv", write to %files%
- foreach %files%, call ProcessFile file=%item%

ProcessFile
- read %file%, write to %content%
- write out "Processing: %file%"
```

`inbox/` held `a.csv`, `b.csv` and `notes.txt`. Printed `Processing: inbox/a.csv`, `Processing: inbox/b.csv` — `notes.txt` is skipped, so you can see `matching "*.csv"` doing its work.

## append
Add Value at the end of a file, keeping everything the file already holds; a `.json` file holds a list, and Value joins it as one more entry (a list adds its rows; a file holding one value becomes a list with that value first). A file that isn't there is made, directories too.

- append "started" to app.log
- add %visit.id% to the end of the file ids.txt
- append %order% to orders.jsonl
- append line %visit% to visits.jsonl
- append %visit% to visits.json
- append line "finished" to app.log
- append %name% to names.txt, putting ", " in front

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Path | `to <file>`, `to the end of <file>` | path | yes | — | the file to add to |
| Value | the content, inline | item | yes | — | what to add |
| Prefix | the step says what is to stand before it, in any words or language | text | no | — | text written just before the value |
| Postfix | the step says what is to stand after it, or asks for the value to go in as a line of the file, which is a line break after it (`Postfix="\n"`) | text | no | — | text written just after the value |

**Returns:** the path that was added to.

## delete
Delete a file or directory at Path, optionally recursively; nothing there is NotFound

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Path | `file '<path>'` | path | yes | — | the file or folder to delete |
| Recursive | `recursive` | bool | no | false | delete a folder's contents too |

**Returns:** the deleted path.

## copy
Copy a file or folder from Source to Destination, optionally overwriting and including subfolders

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Source | the first path, inline | path | yes | — | the file or folder to copy from |
| Destination | `to '<path>'` | path | yes | — | where the copy goes |
| Overwrite | `overwrite` | bool | no | false | replace the destination if it already exists |
| Subfolder | (on by default) | choice<subfolder> | no | include | when copying a folder, copy its sub-folders too |

**Returns:** the destination path.

## read
Read a file's content; optionally resolve %var% patterns in the text before returning

- read file.txt, write to %content%
- read 'config/settings.json'
- read file 'config.plang', ignore nonce, write to %config%
- read 'receipt.txt', load vars, write to %receipt%

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Path | the path, inline | path | yes | — | the file to read |
| Template | load vars, fill in the variables, with variables | choice<template> | no | — | the kind of template the file's text is: plang fills its %variables% from memory |
| Type |  | type | no | — | the type the step forces the file's content to, overriding what the file's extension would make it: `as <type>` or `type=<type>`. `read 'notes.md' as text` is `text`, not the `md` the `.md` extension gives; `read 'data.bin' as image` is `image`. The type itself, its kind or element asked after (as for any coercion). |
| Signature |  | signing.setting | no | — |  |

**Returns:** the file's content. A JSON file is navigable; it is parsed when first navigated.

### Reading as a template

With `load vars`, the read treats the file's text as a template: each `%variable%` in it is filled with that variable's current value. While the text still holds `%variables%` to fill, the read stays lazy — re-read and re-filled at each use, so it reflects the latest values; text with no variables left to fill is kept once opened.

Infrastructure variables are never filled. A `%!…%` name — engine internals like `%!app%`, `%!trace%`, `%!fileSystem%` — is left exactly as written, because a file's content may be untrusted; only the program's own `%variables%` resolve. To put an `%!…%` value into a string, build the string in `.goal` code rather than reading it from a file.

For example, a `greeting.txt` of:

```text
Hello, %name%!
Trace: %!trace.id%
```

read with `load vars`:

```plang
Start
- set %name% = "World"
- read 'greeting.txt', load vars, write to %greeting%
- write out %greeting%
```

prints:

```text
Hello, World!
Trace: %!trace.id%
```

`%name%` is filled; `%!trace.id%` is left exactly as written.

## exists
Check whether a file or directory exists at Path — what "if '<file>' exists", "when the file is there" or an assert that a file is there asks — returning the path, whose truthiness is its existence, to feed a condition or an assert

- check if file.txt exists, write to %fileInfo%
- if 'list.json' exists, write out "there"
- assert the file 'summary.csv' is there

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Path | `check if '<path>' exists` | path | yes | — | the file or folder to check for |

**Returns:** the path itself; whether it exists is the value's truthiness, so `if %x% is true` probes it (a filesystem stat, or an HTTP HEAD for a URL) at the moment you test it.

## save
Write Value to a file at Path, replacing whatever the file held; directories are made as needed. Keeping what is there and adding at its end is file.append. Saving a `%!x.setting%` setting (`save %!llm.setting%`) is not this: that is setting.save.

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Path | `to file '<path>'` | path | yes | — | the file to write |
| Value | the content, inline | item | yes | — | what to write |

**Returns:** the path that was written.

## list
List files in a directory matching an optional glob pattern, optionally recursing into subdirectories

- list files in docs/ recursive, write to %files%
- list files in %folder%
- list files in photos/ recursive, write to %files%, then write out which folders were skipped

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Path | the folder, inline | path | yes | — | the folder to list |
| Pattern | `matching '<glob>'` | text | no | * | which files come back, as a glob |
| Recursive | `recursive` | bool | no | false | whether sub-folders are searched too |

**Returns:** a list of `path` values. On what a step wrote it to, `%files!skipped%` is the list of folders a recursive listing didn't look in (one that can't be read, one the person said no to, or a link that leads to a folder above the one listed), empty when there is none.

## move
Move or rename a file from Source to Destination, optionally overwriting the target

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Source | the first path, inline | path | yes | — | the file or folder to move from |
| Destination | `to '<path>'` | path | yes | — | where it moves to (this renames it) |
| Overwrite | `overwrite` | bool | no | false | replace the destination if it already exists |

**Returns:** the destination path.
