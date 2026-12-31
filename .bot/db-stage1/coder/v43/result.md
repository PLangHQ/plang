# v43: what was changed

| Finding | Change | Test (`EventTests`) |
|---|---|---|
| 1 a restored event | `Source` of `db/table/this.cs` is the data source's name, `[Store]` | `AnEvent_ComesBackWithTheSavedRun_OnItsDataSource` (table and column, one data source and every one), `AnEventOnATableOfEachUser_ComesBackForThemAll` |
| 2 moments that never run | `Refused` on `db.table`, and more in the one on `db.column` | four rows in `APathOfADataSource_ThatNoEventCanBeOn_IsRefused_AtBuildAndWhenItRuns` |
| 3 a goal built later | `on/event.cs`, `Build` | `AnEventOnAGoalThatIsBuiltLater_Builds_WithAWarning`, a whole build |
| 4 looked at again | none | `ATableChangedWhileTheBeforeEventRuns_...`, one that writes and one that reads |
| 5 one question | `IsOn` in `db/event/this.cs` | the class, no behaviour changed |

- **Red before the fix:** the tests of 1 (its two rows on `shop`), 2 and 3. `AnEventOnATableOfEachUser_ComesBackForThemAll` came with the fix and was not run before it.
- **4 by mutation:** without the two lines both tests fail with `DatabaseBusy`. Reverted.
- **A name that can't be read back** as a data source's is refused, not taken for every data source.

## The 1.3 KB

It is in the statements an open database keeps, about ten of them in the bench. Each had got about 125 bytes:

| Part | Bytes, each | Now |
|---|---|---|
| where each column stands (`_at`) | 24 and more | gone: only the rows of an event need it |
| what a value is read from (`_cell`) | 32 | made when the statement first stands on a row |
| `Act`, `Version`, `_table`, and a pointer for each of `_at`, `_cell`, `_missing` | 48 | kept |
| whether it tells, in the cache's key | 8, for each place in the dictionary | kept |

Bench `db`, its `open` cell, on planghost (i5-11300H), one run each: **18.1 KB before, 17.4 KB now**. Codeanalyzer's A, before the
events, was 16.8 there. The load was high, so no time from these runs is worth anything, and they have no row in `record.md`.

**What is kept, about 0.6 KB,** is what lets a statement be prepared once and used again when an event is bound. Without it each step with an event would
prepare its SQL and read the table's columns again. An object of its own for the three would save about 0.15 KB more, for a class nobody needs otherwise.

The bytes a step costs (about 100, the state machines of `Do`, `Read` and `Write`) are as they were: they carry the event through the awaits.

## Not changed

A table's plang form writes its rows without what they were (codeanalyzer, "For the architect"): it is the architect's to decide.
