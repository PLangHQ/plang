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
