# webserver, stage 1 (coder): words and doubts

From `.bot/webserver/architect/plan/brief-stage-1.md`. No server, no ASP.NET, no new member on the locked core.

## Patterns

- **A type per kind, decided at birth** (2): `route.add` and `route.static` are two actions, no flag.
- **One question, one answer** (12) and **a compound name is a dot path** (6): options are one word each (`Size`, `Timeout`, `Cache`), `Webserver` names the server.
- Doubt 2's fix: the goal list already answers "is the held goal still the one?" (`Load`, `Fresh`); `Find` asks the same door instead of answering beside it.

## Steps

1. Baseline: `./dev.sh test`, `./dev.sh ptest` (`baseline-tests.md`).
2. The plan's copy in `test/plan/webserver/`.
3. The actions (webserver, route, response), each `Start` answering `NotBuiltYet` (501), and their teaching (`os/system/modules/…`). The type `webserver` is the module's, and holds nothing.
4. The seven doubts, by running: apps in `scratch/` built by the builder where the words matter, probe tests in C# where an app has to be made or a file changed between two calls. Results in `result.md`.
5. Doubt 2: the test red first, then the fix in `goal/list/this.cs`, with its cost in asks of the disk.
6. The pins the new teaching moves, re-pinned with the diff read. `./dev.sh full` on the last commit.

Questions that need an answer go to `verdict.json`; the smaller ones are settled and said in `summary.md`.
