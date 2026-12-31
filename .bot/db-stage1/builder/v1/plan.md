# builder v1 — run 1 of db stage 1

From `architect/plan/brief-run-1.md`, the Builder part.

1. Build `test/plan/db/app/type/table/ACsvToo.test.goal` with the builder, nothing else in `test/plan/db/`.
2. Read what the decider and the writer were sent for its steps. If `!first`, `!column.list` and the rest are
   built wrong, or are missing from how `table` is described, teach it under `os/system/type/table/`.
3. Read the `.pr` step by step, run the test.
4. `test/plan/kind-is-type/app/type/csv/ReadIntoIsATable.test.goal` was changed by the coder (`%r!count%`) and its
   `.pr` is stale: rebuild it too.
5. A teaching edit re-runs the decider fixtures and page goldens.
