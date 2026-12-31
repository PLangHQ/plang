# v40: review coder v44 and builder v21

1. Diff 80730ae0da..a5b5755430, the touched files whole.
2. The builder's finding (a per-user data source event refused at build): reproduce it, and test the guess about a
   misspelled table, with a temporary C# test.
3. The db part of the bench: v39 left one "select one" reading unconfirmed.
