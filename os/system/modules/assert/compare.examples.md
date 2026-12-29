Step text: `assert %total% equals 40`
Formal: `assert.compare(Left=%total%, Operator="==", Right=40)`

Step text: `assert %retries% is at most 3, "gave up in time"`
Formal: `assert.compare(Left=%retries%, Operator="<=", Right=3, Message="gave up in time")` — the quoted text after the comma is the Message.

Step text: `assert %title% is not empty`
Formal: `assert.compare(Left=%title%, Operator="isnotempty")` — `isnotempty` takes no `Right`.

Step text: `assert %tags% contains "urgent"`
Formal: `assert.compare(Left=%tags%, Operator="contains", Right="urgent")` — the holder before "contains" is Left, what it holds is Right.

Step text: `assert %price% is a number`
Formal: `assert.compare(Left=%price%, Operator="is", Right="number")`

Step text: `assert %paid%`
Formal: `assert.compare(Left=%paid%)` — Left's own truth; no Operator, no Right.

Step text: `assert file 'summary.pdf' exists`
Formal: `file.exists(Path="summary.pdf"); assert.compare(Left=%!data%)` — the file is looked up first and its answer is what must hold.
