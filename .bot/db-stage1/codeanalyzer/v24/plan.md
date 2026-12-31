# v24: review of run 7's end (e3472c457..fac439302)

1. Read the production diff, then the touched files whole. Whose decision first, then OBP 1a/1b, simplification, behaviour.
2. 169's table: what breaks silently (pool end/close, transaction, setup goal, waiting ones, -wal of the old file).
3. Deletion test: break the guards, see DatabaseMovedTests go red.
4. Locked core: added members.
5. Bench `db` A B A B against e3472c457; a cached step's key with no database.
