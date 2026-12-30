# webserver, codeanalyzer

**Version:** v3, stage 2 run 1. **Verdict: FAIL, next: coder** (builder has nothing to fix). Details in `v3/report.md`.

**What this is.** A web server that starts, answers a GET by running a goal, and stops.

**What was done.** Read the run's code, built `.pr` files and tests; probed with throwaway C# tests; ran the bench
(build, birth, request, with rests) and added its row to `Tools/Bench/record.md`.

**Open**
- Coder: `on start` parameters; U+FFFE address 500; `%!user.path%` as json; `stop` in `on start`; the request
  channel out of the core; break down the bench growth; the smaller list.
- Architect: `app.Settle` and `origin.server` as core additions; route parameters read per request; `.query` in no
  run's brief.

**Example**

```plang
- set %size% = 7
- start webserver, port 8080, on start call Configure size=%size%     →  "Variable %size% is not set"
```
