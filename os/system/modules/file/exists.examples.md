Step text: `check if file.txt exists, write to %fileInfo%`
Formal: `file.exists(Path="file.txt")`

Step text: `if 'list.json' exists, write out "there"`
Formal: `file.exists(Path="list.json")` — "if <file> exists" is file.exists feeding the condition: file.exists(Path="list.json"); condition.if(Left=%!data%) { output.write(Data="there") }. A quoted file name tested on its own is text (always true) — ask file.exists.

Step text: `assert the file 'summary.csv' is there`
Formal: `file.exists(Path="summary.csv"); assert.isTrue(Value=%!data%)` — a claim about what is on disk: it is looked up first and its answer is asserted.
