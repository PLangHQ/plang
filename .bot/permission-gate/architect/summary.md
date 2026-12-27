# permission-gate

The plan: `plan/start.md`, the tests: `plan/test.md`. Cut from runtime2 3911f1222 (`schema` merged).

## 2026-12-27: the plan written

Ingi asked which branch is next, and said "Ok" to the permission gate. He went over the plan, added 5 and 6, and said "Start". The test designer has it.

| Stage | Status |
|---|---|
| 1, the gate | pending |
| 2, the listing | pending |
| 3, how long a permission lasts | pending |

## Decisions

| # | Decision | From |
|---|---|---|
| 1 | **An event may see the question, ask for a permission, have the check tried again, and refuse. It never turns a no into a yes.** Held at the gate, one place: what comes back through the events can only refuse, and what opens is the permission module's own answer, asked with no event around it | the architect and security (`schema` 204); told to Ingi 2026-12-27, "Ok" |
| 2 | **The second ask is enough, read in the code:** the check's own work (signatures, identities) runs no event; a permission counts only when the app the place is in signed it; the person is asked by the root app on its own channels, which an app's events and channels never reach, as they pass down only. The last is read and not run, so it gets a test (9) | the architect, 2026-12-27 |
| 3 | **`check permission` on a link outside the app is left out.** I had told Ingi it would come along. The check can't follow every link, since the gate hands it a link's own entry when a link is moved; it would need a new option or a new kind of path, and it opens nothing | the architect, 2026-12-27; told to Ingi with the plan |
| 4 | **A listing skips a folder it can't read and names it in `%files!skipped%`,** empty when there is none. The folder the step names itself is an error, as today. The listing walks folder by folder and doesn't go through a link, as a copy and a delete don't | the architect, 2026-12-27; with the plan to Ingi |
| 5 | **The app that answers for a place may give it without asking anyone, the root too:** its `HandlePermissionDenied` gives, and any path opens. It works today and stays (test 13f). A layer for changing plang's own system files without editing them is in the backlog, not needed now | Ingi, 2026-12-27: "key is I want to give access to any path without asking if I program that into the root system" |
| 6 | **A permission lasts for the run, unless the step says longer** (`for 1 day`, `for good`). `give`'s `Run` goes, `Always` comes, false by default; the shipped handler's `a` says `for good`. It turns round `identity` 64 and 135, told to Ingi with the table. Stage 3 | Ingi, 2026-12-27: "I don't think you need to define 'this run only', that would be default, otherwise you would defined some period"; then "Yes to both" (this, and starting the branch). The option's name and shape are the architect's |
| 7 | **The branch starts, the three stages as they stand** | Ingi, 2026-12-27: "Yes to both, let's go over first what you want to do in this branch"; shown the three with before and after: "Start" |
| 8 | **`list files` doesn't go through a link to a folder, and `%files!skipped%` names it,** as it names a folder that can't be read: it says every folder the listing didn't go into. The link itself isn't in the list, since a folder isn't a file (4 said that it's listed). Run today: a link in the app's folder shows the names of files outside it, and nobody is asked | the test designer's run, 2026-12-27; the architect |
| 9 | **`for good` and a length together fail at run too,** when `Always` is a variable the build can't read | the architect, 2026-12-27 |
| 10 | **The gate has one answer, read one way.** `AuthGate` wraps `Authorize`: it looks at `Exits` and `Success`, and answers null for a yes. Seven callers ask `Authorize` directly and look at `Success` alone (copy and move ×3, the entries of a folder ×2, the screen's socket, the database file), so a question that still waits for its answer reads as a yes there. **`AuthGate` goes, and `Authorize` answers null when the app may, else the answer to hand back.** **Run, and real:** a copy, a move, an entry of a folder and a database file all go on while the question waits; a move takes the file out of its place (tests 24 to 27, red). A link in the folder that is copied asks nothing, since it's copied as a link, and that is right. `path` is locked, so the surface golden is pinned again with this decision: a protected member goes, a public one changes what it answers | Ingi, 2026-12-27: "don't like the AuthGate name, it smells to me like obpv"; asked whether `AuthGate` may go and `Authorize` change what it answers: "Yes you can remove AuthGate" |
| 11 | **A permission question the root asks over a channel that answers later refuses, and stays so in this branch** ("a snapshot is saved from the run's own context, not from inside a task"). It refuses, so it opens nothing. Backlog, beside "ask user, stateful and stateless" | the test designer's run, 2026-12-27; the architect |

### Replaced decisions

| What | By | Now |
|---|---|---|
| 4: the link to a folder is listed | 8 | it is named in `%files!skipped%`, not in the list |
