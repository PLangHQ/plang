# Permission Module

What an app may read, write, delete and run, and how it gets more. A permission belongs to an app, never to whoever runs it: every actor in an app has the same access.

## What needs no permission

- **The app's own folder.** An app reads, writes, deletes and runs anything in the folder it sits on, an app inside that folder included. Programs and DLLs it runs or loads from there ask nothing either.
- **What ships with plang** (the `os/` folder) can be read and run.

An app's stores, the `.data` folders, are not reached by file steps at all: a step that reads or writes there is refused with `PermissionDenied`, and nobody is asked. An app reaches its own stores through the steps that keep things (settings, identities, the database).

[Files and permissions](../../doc/files-and-permissions.md) says what this means before you run an app you didn't write.

## Everywhere else: the app is asked

Any other place (a path starting with `//`, another app's folder, a URL read as a file) needs a permission from the app the place is in: the nearest app whose folder holds it, or the root app for a place no app holds. When a step needs one the app doesn't have, plang asks first, through the holder, without the step saying so. The step fails with `PermissionDenied` only if the answer is no:

```
Allow an app to read "//data/photo.jpg"? The app in "//apps/photos" asks for it. y: for this run, a: always, n: no, or say for how long
```

The question names what is asked for first and the asking app last, by the folder it is in.

| Answer | What happens |
|---|---|
| `y` | Allowed until this run ends. Nothing is stored |
| `a` | Allowed and stored in the asking app, for every later run |
| `n` | Refused: the step fails with `PermissionDenied` |
| words, like `for 10 minutes` | The model service proposes a length of time and you are asked `Allow it for 10m? y or n`. Only `y` gives it; it is stored until it ends |

A permission is for one place and one verb (`read`, `write`, `delete`, `execute`). Read never covers execute. With no one to answer, nothing is given and the step fails.

A yes to a folder covers what it holds for a step that takes the folder whole: `copy`, `move`, `delete`, `pack` and a recursive `list`. A step that names one file in the folder asks about that file, unless a permission with a wildcard covers it. A link that leads out of the folder is asked about on its own where a step follows it.

After a yes the step goes on by itself. A step can handle a no with `on error`.

Nobody is asked about a path that holds a wildcard, about a path (or an asking app's folder) holding a `"` or a character that changes how the text around it shows, or about a place in `.data`. Those are refused.

## What an app's events can do

Asking is a step like any other, so an app's events run around it, and an app can replace the goal that handles a refusal. They can see the question, ask for a permission, have the check tried again, and refuse. They can't turn a no into a yes: cancelling the check, ignoring the error or recovering from it leaves the step refused with `PermissionDenied`, because only a permission the holding app gave opens a place.

Two things are trusted further. A DLL the app loads itself can answer anything, as it can do anything else your user can. And the app that answers for a place may give it without asking anyone, the root app too.

## Changing how an app asks or answers

Two goals ship with plang, and an app replaces either with a file of its own at the same path in its folder:

| Goal | What an app's own file changes |
|---|---|
| `system/event/PermissionDenied.goal` | What this app does when it is refused |
| `system/permission/HandlePermissionDenied.goal` | How this app answers another app asking for a place in its folder |

The shipped handler is:

```plang
HandlePermissionDenied
- ask user 'Allow an app to %verb% "%path%"? The app in "%folder%" asks for it. y: for this run, a: always, n: no, or say for how long', write to %answer%
- if %answer% is 'n', throw error key 'PermissionDenied', status 403, "%verb% %path% was refused"
- if %answer% is 'y', give %identity% permission to %verb% %path%, return it
- if %answer% is 'a', give %identity% permission to %verb% %path% for good, return it
- ask llm "How long is '%answer%'? Answer like 10m, 2h or 7d, or 'no' if it refuses or isn't a length of time.", write to %time%
- if %time% is 'no', throw error key 'PermissionDenied', status 403, "%verb% %path% was refused"
- ask user "Allow it for %time%? y or n", write to %sure%
- if %sure% is not 'y', throw error key 'PermissionDenied', status 403, "%verb% %path% was refused"
- give %identity% permission to %verb% %path%, expires in %time%, write to %given%
- return %given%
```

It gets `%identity%` (the asking app's public key), `%verb%`, `%path%` and `%folder%` (where the asking app is). Its first `%!data%` holds the same four (`%!data.path%`).

The root app answers for every place no app holds. It reads `/system/` from the `os/` folder only, so no file of yours replaces its handler.

## Actions

### check

Whether this app may act on a path: ok, or `PermissionDenied`. In the app's own folder it is ok.

```plang
- check permission to write //var/data/report.csv
- check permission to read %file%, on error call NoPermission
```

A refused check is handled like any refused step, so plang asks the holder.

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Path | path | yes | The place asked about |
| Verb | verb | yes | `read`, `write`, `delete` or `execute` |

### give

Give an app permission on a path. A permission counts only when the app the path is in gave it, so a step gives its own app's places; one given for a place outside this app counts for nothing. Giving asks no one.

A permission lasts until the asking app's run ends, unless the step says longer: a length of time, or `for good`. A step that says both doesn't build.

```plang
- give permission to %identity% to read /data/*, write to %permission%
- give %identity% permission to run /bin/tool for 1 day
- give %identity% permission to read %path% for good
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Identity | identity | yes | — | The app it is for. Only its public key is kept |
| Path | path | yes | — | Where. A path with a wildcard (`*`, `?`) covers every path it matches |
| Verbs | list | no | read | What it allows |
| Expires | duration | no | — | How long it lasts. Left out, and not `Always`: until the asking app's run ends, held in memory, never stored |
| Always | bool | no | false | For good. Not together with `Expires` |

**Returns:** the path carrying the permission (`%x!permission%`), signed by this app. Giving stores nothing.

A permission on a URL with a `*` also covers an address with `%2F` in it, which many servers read as `/`. Give one only for a server you trust with all of it.

### request

Ask for permission on what this app was refused. The shipped `PermissionDenied.goal` does this; a step needs it only in an app that replaces that goal.

```plang
- on error key 'PermissionDenied', request permission for %!error%, then retry
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Error | error | yes | The error the step failed with, whole (`%!error%`) |

## Errors

| Error key | Meaning |
|---|---|
| `PermissionDenied` (403) | The app has no permission for this place and verb. `%!error.path%` and `%!error.verb%` say which. A place in an app's `.data` says that no permission gives it |
