# v31 plan: run 9

Scope: diff 810b25ad1..c864e310e (production). Brief: architect/plan/brief-run-9.md, its codeanalyzer part.
1. Passes 1-4 on the new build list, source list, setup, sqlite list/schema/connection.
2. The architect's questions: one list or two; "which data source is a step on" answered once; bench `db`, upsert,
   opening one more with 10,000 open.
3. Probes in C# for suspected behaviour faults (reverted), bench, report, verdict.
