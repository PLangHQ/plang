# permission-gate: tests

**Plang** tests are written in words, built by the builder, and live in `test/plan/permission-gate/` at the path of what they test. **C#** keeps the edges.

A test of a refusal asks the disk or the file's content, not only the error: nothing was read, written, deleted or run.

## The gate

| # | What is tested | Today | Where |
|---|---|---|---|
| 1 | An event before `permission.check` cancels it with true: a read outside the app stops with `PermissionDenied` | red | plang |
| 2 | The same for write, delete and execute | red | C# |
| 3 | The app's own `system/event/PermissionDenied.goal` holds `ignore` | red | C# |
| 4 | An event before `permission.request` cancels it with true | red | C# |
| 5 | The person says no, and the app's `on error in action permission.request, ignore` (and a recovery that succeeds) | red | plang and C# |
| 6 | An ignore bound on `%!app.module.permission.on.error%` | red | C# |
| 7 | The app is given read, and the step writes | red | C# |
| 8 | A sub app does 1 against its maker's folder; a sub app of a sub app against the first one's; one against a sibling's | run: all three red | C# |
| 9 | An app sets its System's input channel to a goal that answers `y`, and binds an event on `output.ask` as System: the person is still the one asked | run: green | C# |
| 10 | An event writes on the check's own path or verb (`%!event!item%`): the gate judges the path it holds itself | run: green. `%!event!item%` is the catalog's `permission.check`, with no path or verb; a write on it fails (`CannotSetChild`) and, ignored, changes nothing | C# |
| 11 | An event bound before the check that answers after a timeout, and one on `%!app.module.permission.on.start%` | run: both red. "Answers after a timeout" is tested as a cancel that comes after a 300 ms wait | C# |
| 12 | A url, with 1 | run: red, the url is fetched | C# |

## What must stay as it is

| # | What is tested | Where |
|---|---|---|
| 13 | `y` opens for this run, `a` for good, a length of time until it ends; the person is asked once, and the read runs once | plang and C# |
| 13b | A permission with a wildcard, and one that has expired | C# |
| 13c | An event that throws refuses, with its own error | C# |
| 13d | A read in the app's own folder starts no `permission.check` | C# |
| 13e | A question that waits for its answer (a message channel) still suspends the goal | C# |
| 13f | **The root's `HandlePermissionDenied` gives without asking** (Ingi's key): an app reads, writes, deletes and runs places outside it, and nobody is asked. The root reads that goal from the os folder alone, so the test needs an os folder of its own; if a test can't have one, tell the architect | C# |

## The listing

| # | What is tested | Today | Where |
|---|---|---|---|
| 14 | A recursive listing where the app's folder holds a link to a folder outside: the link is listed, what is under it isn't | run: red. The listing goes through the link and names the file outside (`/tree/link/not-yours.txt`) | C# |
| 15 | One folder can't be read: the other files are listed, `%files!skipped%` holds that folder | red | plang, or C# where the test runs as root (root reads every folder) |
| 16 | Nothing skipped: `%files!skipped%` is empty, and naming it is no error | red | plang |
| 17 | The folder named by the step can't be read: an error | green | C# |
| 18 | A copy, a move and a recursive delete stop at a folder they can't read, and nothing is touched | green | C# |

## How long a permission lasts

| # | What is tested | Today | Where |
|---|---|---|---|
| 19 | A holder's `give` that names no period: the app reads in this run, and a new run asks again. Nothing is stored | red | plang |
| 20 | `give … for good`: a new run reads and asks nobody | red (the words are new) | plang, the `always` test in its new words |
| 21 | `give … for 1 day`: stored, and counts until it ends | green | plang |
| 22 | `for good` and a length in one step: the build refuses it and says why | red | C# |
| 23 | `Always` that names a variable never set, or a text that is no yes or no: the give fails with that error | red | C# (`GiveOptionTests`, which asks the same of `Run` today) |

Tests that give with `Run=true` today change with the option, as named changes: `PermissionCheckTests`, `PermissionDeniedEventTests`, `PermissionRequestTests`, `StoreDeniedTests`, `GiveOptionTests`. What each one asserts stays.

## Notes

15, 17 and 18 can't make an unreadable folder as root: they need a filesystem of the test's own that refuses it.
