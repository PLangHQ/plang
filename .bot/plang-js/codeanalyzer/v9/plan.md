# codeanalyzer v9: plang.js stage 2a, the round on v8's findings

Scope: `6f1eba6e7..b4d32e67c` (`js/plang` and its two tests), each touched file read whole.

1. Is "this site?" answered once now: grep every read of origin and protocol; walk the callers.
2. `Signature.under`: nothing left that reads it.
3. See the coder's new row go red under the old rule.
4. OBP and smells, simplification, readability, behaviour, deletion.
5. Bench: only if a measured part is touched.
