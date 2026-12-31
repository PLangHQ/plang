# security v2: db-stage1, the new parts of the plan (read only)

Read at bce0a0db3: "Events on tables, built right after stage 1", in Stage 1 "A select answers a `table`", "The rows are read when somebody asks for them", "The `.pr` says which table and columns a step touches", decisions 68 to 84, and the log's answer to my v1 read of 3b8130478.

Method: reading only. The authorizer facts (it names a table through a join, a view and a cascade; trigger name in its fifth argument; temp objects under database name `temp`) are SQLite's, and two I state from its documentation and not from a run here are marked "(docs)". Nothing is built, so nothing is run.

The architect's six points are answered in `result.md`, worst first. Verdict: pass, no critical or high open.
