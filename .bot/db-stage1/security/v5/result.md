# security v5: db-stage1 run 2, judged 5a451bd9d: PASS

No action reaches this code yet, so each open item is latent. Probes were temporary C# tests on planghost, removed after.
The static scan did **not** run: semgrep isn't installed in this container.

## The brief's points

| Asked | Result |
|---|---|
| Two holders, from two threads | Held. 3000 rounds of dispose (twice) against a run on the same holder: no wrong value; the late run got `ObjectDisposedException` (2980 times) |
| A kept statement under another list | Not reached. Kept by (SQL, list), the list a record, so `query` and `select` differ. Read from code |
| A value from the run before | Not reached. `Give` resets and clears, and every `@name` must be bound again. Read from code |
| An old view | A *kept* statement holds none. A *half-read* one does: finding 1 |
| Another statement between two reads | It runs under its own list, and a change reads the open answers first. Read from code |
| The file: gate, no make by a read, look before open | Held. See the note on linked companions |

## Open, all low

1. **A half-read select shows the next select on its connection the old data.** Probed, file database: connection A half
   reads `select x from t`, B inserts, A's `count(*)` says 3 and B's says 4. It is SQLite's read transaction. It matters
   only if run 3 keeps one connection over several steps: then a later step reads stale rows. Decide it in run 3.
2. **An endless or huge select is read into memory with no limit** when its connection goes back, or before a change on it,
   while somebody has the table. A view in a database somebody gave is enough to make `select * from it` endless. Only a
   cancel stops it, and `answer.Stop` is the context's token *at the time of the read*, not the selecting step's, so that
   step's time limit no longer applies. Read from code, not run. The coder's summary says the first half.
3. (run 1, unchanged) `temp` is reachable by `query`'s pragmas, a no-column read and `drop … if exists`. With events.

## Closed since run 1

- Two holders of one connection: `Take` hands out a new holder each time, and the old one does nothing.
- Nothing stops a statement: the progress handler does, on cancel.

## Notes, not findings

- **Linked companions.** `Look` checks the place the gate judged, which for a `-wal` that is a link is the link's target,
  while SQLite opens the name. With a link at `-wal`, `-shm` or `-journal` of an existing database, the bundled SQLite
  refused to open and the target was untouched; for a new database it replaced the `-wal` link with a file. So it holds,
  by SQLite's behaviour, with no test of ours on it. Cheap to make ours: refuse a companion whose place isn't the database's
  place plus the suffix, or pin the refusal with a test.
- **For run 3:** no list allows a transaction today. When one does, a connection that goes back must roll back, or the next
  holder gets the open transaction.
