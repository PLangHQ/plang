# Brief for run 12: three small things before the merge

The chain is coder, builder, codeanalyzer. Run 11 is read by the architect and stands (2f671ec32). runtime2 is still c37cb067b, which is in the branch. Nobody merges into runtime2: the architect starts that when this is through.

It's an hour's work at most. Nothing else is taken; what is found goes in the report.

## Coder

1. **A data source's name counts as said only as whole words** (193; security 22). `select price from sale in the database`, answered with `Source="data"`, builds today, since `data` is a piece of `database`; so does `Source="shop"` for `in the workshop`. `in the database` is what people write, and `data` is the program's own database, so the step would run there with no word. In `goal/step/this.Validate.cs`, where the name is judged now, and only for a name: other texts are judged as they are.
   - A letter or a digit of any language beside it makes it another word (`þ`, `é`). `users/%user.id%` and `shop/main` are found as they are written, beside a comma, a quote or the end of the step too.
   - What stays: `data` in the words `data source`, and a data source with the name of a table. There the teaching holds.
   - Tests beside `ADataSourceTheStepDoesntSay_StopsTheBuild` and `ADataSourceTheStepSays_IsBuilt`.
2. **`create index on users, email` gets a plang test,** in just those words, as they stand in "What the developer sees" of `start.md` and nobody has seen them built (auditor v36, 1). In a `Setup.goal` under `test/plan/db/module/db/setup/`, with its line in `test/plan/db/start.goal`. It holds what a developer would notice if the index weren't made: say in the test what that is.
3. `./dev.sh full` on your last commit, its counts and its reds by name. The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`.

## Builder

4. Build that test.
5. **What `begin transaction` builds as today,** measured and nothing changed. Transactions are stage 3. In a goal with two inserts after it, in English and Icelandic, five builds each: `begin transaction`, `begin transaction on data`, `insert %order% into orders, in a transaction`. Each has to stop the build, or fail when it runs. **If one of them builds and runs with no word, end with the verdict `question`** and say which: somebody would believe that their rows are saved together or not at all, and the architect settles it before the merge.
6. **`in the database`,** in a goal that has `set data source users/%user.id%`: a select, an insert and a delete that end with those words (`í gagnagrunninum` in Icelandic), five builds each. The step runs on the user's database: no `Source` in the `.pr`.

## codeanalyzer

7. Points 1 and 2 and nothing else. No bench: nothing here runs in a program.
