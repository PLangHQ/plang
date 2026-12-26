# v23 plan: review d15727945 and 0ab13c34e (the fix for v22)

1. Rerun v22's repros and probes.
2. The architect's asks: does a taken-out row let go of the list, first asks at once, kept twice and nested `then`s, `make.Kept`
   and `holder`, a holder that makes a value anew (for `Change`), parts settled once for many rows.
3. Cost against 9d850d080.

Not run: the two long tests (the test designer's), the full gate (the coder's), the bench (load 10 to 30).
