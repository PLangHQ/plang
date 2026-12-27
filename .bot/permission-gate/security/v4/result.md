# The silent `file.exists` (4c026bf19): explained as far as the shape, not the cause

**Shape** (no race, no flipping): a sub app B reads `.exists` of a path in its maker M's folder, outside B's own. The app
stops for good: nothing printed, no question, M's `HandlePermissionDenied` never reached, CPU idle.

```
file.exists(Path="../private/p.txt"); variable.set(Name=%r%, Value=%!data%)
output.write(Data="%r.exists%")                                              / never returns
```

- With or without the maker's handler, with or without `on.error`.
- **Also on the parent commit 3911f1222**: not from this branch.
- A path outside the maker (`../../out.txt`) asks its question, gets end of input, answers PermissionDenied.
- `file.read` of the same maker path reaches M's handler and answers PermissionDenied.
- `file.exists` whose answer is never read does nothing: the gate is asked when `.exists` is read.
- Not a waiting question (the architect's suspect): no prompt is written, and stdin is at its end, which answers others.
- `dotnet-stack` shows no thread in plang code: an await that never completes. Async stacks need a dump, which needs
  ptrace (refused here). The cause is not found.

**Severity (low):** a sub app stops itself, and the maker's `app.start` waits with it. A sub app can do that with a loop.

**The race probe:** its `stat` case hangs on this, so the Stat race (decision 70) must use a path outside the maker.

## The cause (the architect's, run): a write holds its stream while the value is read

`channel/type/stream/this.cs:73`. On 4c026bf19:

| probe | result |
|---|---|
| maker's handler only throws | answers PermissionDenied, "M refuses" |
| same path read by `condition.if`, no write around it | the handler is reached and writes; PermissionDenied |
| one app, `before permission.check` writes, `output.write` of an outside path's `.exists` | hangs, nothing printed |
| the same with `condition.if` in place of the write | the event writes, the question is asked, it answers |

So it is no matter of permission or sub apps: anything that writes to the same stream while a written value is read
waits for itself. Older than this branch; the architect puts the fix on the next one.
