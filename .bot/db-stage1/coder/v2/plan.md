# Run 1, round 2: what codeanalyzer v1 found

1. **`or`:** tests first, seen red: an `or` in an `or`, on a plain list and on a table, and one under an `and`. Then the rows
   none kept are taken out of the list itself, never of a copy, so the kept ones stay the same elements. No new member on
   `list`: reaching `list.Of` from the query is the cleaner fix and is the architect's to allow (proposed in the summary).
   A program's structure still answers a plain list and isn't changed; it gets a test.
2. `table.Write(IWriter)` goes; a test says where a secret in a row is. The golden loses that line, under 75 and 76.
3. A write to a column is refused in the table's words. Still refused: whether it should reach the first row is the
   architect's.
4. The small ones, except the double dispose: it needs something handed out for each `Take`, and belongs to run 2, where the
   pool is first shared.

Pattern: the value answers.
