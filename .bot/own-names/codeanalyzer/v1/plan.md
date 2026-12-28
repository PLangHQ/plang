# own-names — codeanalyzer v1

The one code review, begun at ca4e93198 and moved to c3dcc04ef, against runtime2 eb1834c49.

1. Read the diff; five passes.
2. The architect's points: the type test in the hop, lost or shared properties, `!kind`, bytes; then `source.Tells` and
   the late opener.
3. Throwaway probes and mutations, all reverted.
