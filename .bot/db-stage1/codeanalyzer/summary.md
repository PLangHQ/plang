# db-stage1 — codeanalyzer summary

**Version:** v2. **Verdict: QUESTION** (for the architect). Judged `057389878`. Full findings: `v2/report.md`.

## What this is

Run 1 of stage 1 of the db module: SQLite opened with a list of what each statement may do, and `table` made a kind of
`list` (what a csv is, and what a select will answer).

## What was done

v1 failed on an `or` inside an `or` answering no rows. The coder's round 2 fixed that and v1's other findings; the
touched test classes pass, and the builder had nothing to rebuild.

One thing is left. `or` can't ask `list.Of` (`private protected`), so it imitates it, and on a `list<dict>` it answers
`list<dict>` where a comparison and `and` answer `list`.

```csharp
// now
var same = (List)rows.Retype(rows.Type);
var kept = same.Add(new List(plain));
if (ReferenceEquals(kept, same)) … a plain list
…RemoveAt per dropped row
// with `list.Of` internal (needs the architect's yes), as Where does it
return await the kept rows through rows.Of(…, context)
```

## Next

- The architect answers. Yes to `list.Of`: the coder changes `or`, then codeanalyzer looks at that. "Leave it": run 1
  is a pass, and the tester is next.
- Run 2's brief has to carry the double dispose of a pooled connection (v1, not fixed yet).
