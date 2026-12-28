# last-answer: decision 28 (ac465ae7c) and decision 30 (4848e80b6)

**Closed by bd48e5c9b:** the record is made between `Dispatch` and the after clauses too. With that line taken away
both `TimeoutRecordTests` fail (`sleep Timeout` for `sleep ServiceError, sleep Timeout`; `call Timeout` with no sleep
before it); with it, 2 of 2.

ac465ae7c was: **FAIL** (coder), one line. 4848e80b6: clean, one note. Probes were throwaway C# tests, deleted; one announced
mutation, reverted. No whole suite and no bench.

## ac465ae7c: recorded once, at the end of the attempt

### 1. A throw out of an after clause leaves with nothing recorded
`Attempt` records after `Clauses.after.Start` and `Settle`. `on.timeout`'s after throws when an outer deadline has
cancelled (`module/on/timeout.cs:61`), so the attempt leaves before the record. `Dispatch` used to have recorded by
then.

The run's `%!error.list%`, with `Dispatch`'s record put back (as before) against HEAD:

| steps | before | ac465ae7c |
|---|---|---|
| `timer.sleep(3s); on.timeout(200ms)` | ServiceError, Timeout (both at the sleep) | Timeout |
| `call Slow; on.timeout(200ms)`, Slow: `sleep 3s; on.timeout(10s)` | ServiceError **at Slow's sleep**, ServiceError at the call, Timeout | Timeout, at the call |
| the same, Slow's sleep with no timeout | the sleep twice, Timeout | the sleep, Timeout |

Row 1 is the loss the coder named. Row 2 is not named: the step that was cut off is nowhere in the record, so neither
`%!error.list%` nor a dump says where the run was stuck.

Fix, one line, both rows: record also before the after clauses (`if (answer or dispatch's data).Error`, between
`Dispatch` and `Clauses.after.Start`). `Record` keeps an instance once, and `%!error%` still reads Timeout, the later
one. Probed in its equivalent form (the record back in `Dispatch`), which gives the "before" column.

A before event's failure is now recorded on the action's frame, which is new and is what 28 asks. Nothing else that
recorded before is gone, by reading: the resolve error, the stale property, the missing variable and the handler's
failure all reach the end record unless an after clause replaces or throws.

## 4848e80b6: a call that isn't waited for gets the options as it starts
Right place: the event's call, which is what knows its own `Parallel`. `Get(context)` answers nothing for any data but
an option or a reference. `OnItsOwnTests` 4 of 4. A `Parallel` only a setting turns on isn't seen (accepted).

### Note: one call down, the options are live again
A waited before event whose goal does `call Log, don't wait`, with Log writing `%!event!data.value%` after the program
has changed the variable, writes the **later** value (`two`, `one` was saved). Log reads its caller's event, and the
event's own call was waited for. Passed as a parameter (`call Log value=%!event!data.value%`) it is settled where it is
read. For the architect: the same rule as 30, or live as `%!event%` is.
