# v48: the table asks whether a row is replaced

From `codeanalyzer/v43/report.md`, at 57ceec54c.

Pattern: the first asker loads it; one question, one answer, on the element.

1. The hook's table works out once what its statement does to rows that go, when it guards an update, and answers the error itself.
2. The statement is asked for a table by name, and asks the schema the first time.
3. From the notes: the schema asks one question for a table, not four.
