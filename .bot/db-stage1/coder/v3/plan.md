# Run 1, round 3 (`architect/plan/brief-run-1.md`, "Round 3")

Pattern: one door (`list.Of` answers "some of my rows").

1. Measure what `where or` on 20,000 rows allocates now (a probe, not committed).
2. A test: a `list<dict>`, one row kept, by a comparison, an `and` and an `or`; each answers `list`. Seen red for `or`.
3. `list.Of` and `table`'s override: `private protected` to `internal` (98). Nothing else on `list` opens.
4. `or` holds the elements once, in one row list, and answers those any condition kept through `rows.Of`, in order. The
   clone, the empty list, `RemoveAt` and the structure's arm go.
5. Measure again; the golden mustn't move; `./dev.sh full` on the commit.

Baseline: `../v2/gate-tests.md` (df7c80b69; only `.bot/` has changed since).
