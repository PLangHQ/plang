# v26: run 7, the end, third round (code 95dd830f6, against f3b967bf1)

1. The diff: the db module and one test. Read the touched files whole.
2. v25's findings: the second look, the fact kept twice, the names.
3. The five passes and the shape smells on what changed: locks, the order of remove and find, the guard the new test holds.
4. Deletion test on the new and moved guards.
5. Bench `db`, A B A B against 761d3a40c (the bytes of a reopen).
