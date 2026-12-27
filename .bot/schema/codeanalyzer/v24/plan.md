# v24 plan: review a7ae1ac79 and 73ecf913a (a kept list names its rows' schema once)

1. The architect's four asks: what else reads back as a row (`make.Entry`), `Source.Type` when nested, what a row holds,
   `holder` reading the slice again (big form, first asks at once).
2. Kinds of row, fresh against kept (store, snapshot, twice).
3. What holds the memory, by walking the row's object graph.

Not run: the bench (load 10 to 30), the two long tests (the test designer's), the full gate.
