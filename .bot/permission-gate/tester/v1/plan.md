# tester v1 — permission-gate, at cfc2f2c5d

Parent: runtime2 3911f1222.

1. The full gate on a fresh binary (`./dev.sh full`). One known red: `ATeachingFileThatCantBeRead_…` (root).
2. The llm tests live, `--test.setting.llm=live`.
3. Break the code where a mistake costs most: the gate's second ask, `Clear`, the move with overwrite, the
   whole-or-nothing write, a listing's links. Each reverted.
4. `S537_ARowTakenOut_…`, `S626_…("I liked it, sent-7731, 4411")`, `FiftySchemas_…`, `S219a_Doubles…`: many runs under
   load; test or code, for each.
5. As a user that isn't root: a writable file in a folder that isn't (34), an unreadable folder in a listing.

`coder/baseline-failures.txt`: none on the branch.
