# permission-gate

The plan: `plan/start.md`, the tests: `plan/test.md`. Cut from runtime2 3911f1222 (`schema` merged).

## 2026-12-27: the plan written

Ingi asked which branch is next, and said "Ok" to the permission gate. The plan is written and waits for his go; nothing is built.

| Stage | Status |
|---|---|
| 1, the gate | pending |
| 2, the listing | pending |

## Decisions

| # | Decision | From |
|---|---|---|
| 1 | **An event may see the question, ask for a permission, have the check tried again, and refuse. It never turns a no into a yes.** Held at the gate, one place: what comes back through the events can only refuse, and what opens is the permission module's own answer, asked with no event around it | the architect and security (`schema` 204); told to Ingi 2026-12-27, "Ok" |
| 2 | **The second ask is enough, read in the code:** the check's own work (signatures, identities) runs no event; a permission counts only when the app the place is in signed it; the person is asked by the root app on its own channels, which an app's events and channels never reach, as they pass down only. The last is read and not run, so it gets a test (9) | the architect, 2026-12-27 |
| 3 | **`check permission` on a link outside the app is left out.** I had told Ingi it would come along. The check can't follow every link, since the gate hands it a link's own entry when a link is moved; it would need a new option or a new kind of path, and it opens nothing | the architect, 2026-12-27; told to Ingi with the plan |
| 4 | **A listing skips a folder it can't read and names it in `%files!skipped%`,** empty when there is none. The folder the step names itself is an error, as today. The listing walks folder by folder and doesn't go through a link, as a copy and a delete don't | the architect, 2026-12-27; with the plan to Ingi |
| 5 | **The app that answers for a place may give it without asking anyone, the root too:** its `HandlePermissionDenied` gives, and any path opens. It works today and stays (test 13f). A layer for changing plang's own system files without editing them is in the backlog, not needed now | Ingi, 2026-12-27: "key is I want to give access to any path without asking if I program that into the root system" |

### Replaced decisions
