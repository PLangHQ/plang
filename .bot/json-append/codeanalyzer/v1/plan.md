# json-append — review plan

One review (architect). Diff `4aee30b31..12b1d52a0`; `error-type-name`'s changes are reviewed already and left out.

1. Every write that lands in a file: takes the lock once, never twice, never waits for itself.
2. The disk's `Append` when it breaks, and when putting back fails.
3. json's `Append` against unusual valid files (run). Decision 8: a list is judged by its begin and end.
4. Names, the locked core's added members, the shape smells.
5. Bench last (the builder measures now), then `verdict.json`.
