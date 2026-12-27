Step text: `assert %hasText% is true, "a built-in type is one of the app's"`
Formal: `assert.isTrue(Value=%hasText%, Message="a built-in type is one of the app's")`

Step text: `assert %flag% is true`
Formal: `assert.isTrue(Value=%flag%)`

Step text: `assert file 'report.pdf' exists, "the report was written"`
Formal: `file.exists(Path="report.pdf"); assert.isTrue(Value=%!data%, Message="the report was written")` — the step claims the file is there on disk, so it is looked up first and its answer is asserted. A file name written as Value is only text, which is always true and checks nothing.
