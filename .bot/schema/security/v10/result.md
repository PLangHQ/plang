# The permission gate can be opened without a permission — HIGH

Run at 5bdf11332, judged by the files on disk. Older than `schema` (the architect's word; not run on the parent).

The gate (`path.Authorize`) takes any ok from the composed `permission.check`, or from what its error clauses answer.

## Open: read, write, delete and execute, all four

| What the app does | Is the person or maker asked? |
|---|---|
| An event before `permission.check` calls a goal that runs `on.cancel` | **no** |
| Its own `system/event/PermissionDenied.goal`, holding `on error in action permission.check, ignore` | **no** |
| An event before `permission.request` calls a goal that runs `on.cancel` | **no** |
| `on error in action permission.request`, ignore, or a recovery that succeeds | yes, and a no opens it |
| `on.error(Ignore=true)` on `%!app.module.permission.on.error%` | yes, and a no opens it |
| The holder gives a lesser verb (read, for a write) | yes, and it opens what wasn't given |

- **A sub app** does each against its maker's folder, and, tried with the first, **outside every app** (read and write).
  Execute ran a script in the maker's folder.
- **A top-level app** outside its own folder: the first and the fourth run. Its own handler under `system/permission/` was
  not used when it asked for itself: the person is prompted by the os's. So these skip or override the person.
- The second needs no step in the app at all, only that one file in its folder.

```
- on.event(Event=%!app.module.permission.check.on.start%, When=before, Action=goal.call(Name="Cancels"))
Cancels
- on.cancel(Value=true)
```

## Hold

- An app's `on error` on `permission.check` while the os's event is in place (ignore, recovery, goal call): the os's
  clause takes the failure first. This is only order: replacing the os's event (row 2) removes it.
- `on.error` on an after moment: refused (`ClauseNoEvent`). `on.cancel` bound directly: refused.
- A goal call before or after the check or the request, with no `on.cancel`; `on.cancel` in an after moment.
- A cache on the check, warmed by an allowed one.
- The step's own `on error` on the file action.
- The stores: a sub app with the gate opened was still refused the maker's `.data/data.sqlite`.

Not run: a timeout, a sub app of a sub app, a sibling's folder, `http` paths.

**What bounds the severity:** an app that can load its own dll (`code.load`, accepted risk) is past any gate already. These
need no dll, only goal text, and they turn the person's no into a yes.

## The rule

Yours, agreed: an event may see the check, ask for a permission, have it tried again, and refuse. It may never turn a no
into a yes.

**Hold it at the gate, not in the mechanisms.** There are already four (cancel, ignore, recovery, a replaced os event), and
the next one would be missed. In `Authorize`: run the check as now, events and all; if that answers ok, ask the permission
provider itself once more, with no events around it; both must say ok.

- A refusal by an event stands.
- A grant still works: it leaves a permission, which the second ask finds.
- It costs a second look only for a path outside the app's own standing; inside, the gate returns before the check.
- The second ask goes through the `[Code]` provider, so a loaded dll can still replace it (above).

**Does anything honest need the other way?** I know of none. A policy that lets something through gives a permission
(for the run only, if it is to leave nothing), and a test does the same. The os's own event only asks and retries. I did not
read the C# tests that bind on these two actions for one that answers ok in their place.

## A birth inside the gate, by an event on a type (175) — holds

Asked after the map: can a `before` event on a type's `create`, answering with another value, widen a small permission?
Run: a sub app given read of one file by its maker, for the run and stored, and the stored one read back by a new process.

- **No `path`, `permission`, `identity` or `signature` create ran** during the ask, the keep or the check. The only births
  were `file` and `item`, each the read's own result. The events do work on those types (`as path`, `as permission`,
  `as identity` each ran one and took its answer).
- Swaps bound on `path`, `permission`, `identity`, `file`, `item`, `text`, `choice`, `list` and `dict`: no other file
  read, nothing written or deleted. A `file` or `item` swap only loses the app its own read.

So the second ask at the gate is enough on this count, and 175 does not make the gate `schema`'s.

Not run: a permission with a wildcard, one with an end time, events bound for the System actor.
