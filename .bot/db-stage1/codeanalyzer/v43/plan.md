# codeanalyzer v43: the third run of events on tables (coder v47)

Judged: `dedf2d91dd` (code `3e178c14cc`), diff against `403ff92752`.

1. The five passes on the six touched files, with the OBP smells.
2. Probes for ways round the new guard: `without rowid`, a second unique index, foreign-key actions.
3. What a deleted row costs, with and without the new call.
4. `EventTests`, and the db part of the bench.
