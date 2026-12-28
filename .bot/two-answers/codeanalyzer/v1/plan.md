# two-answers — review plan

One review, at the end (architect). Production diff `27b9d542d..` (16 files), each touched file read whole.

1. Diff, then each file: the five passes; mark each finding blocking or not, and caused here / older smell in a touched file / backlog.
2. Non-private members added in locked folders, each with the decision that holds Ingi's yes.
3. Run what looks wrong: probes for concurrent appends, a dropped HTTP body, what append writes per file type.
4. See the branch's tests go red (announced mutations, reverted).
5. Folder move: read at 146a4d986; `kept` and the bench wait for the last hash.
