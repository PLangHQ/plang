# tester v19: run 6, the build knows the tables

1. Build, run the db C# tests and `plang --test`, compare red names with the baseline.
2. Break the brief's points and see a test go red. Break the lines around them that no point names.
3. For a break nothing notices, write a throwaway test: green on the code, red on the break.
4. Read the builder's rebuilt `.pr` files.

The full C# sweep isn't run again: only `.pr` and `.bot` changed after the coder's gate on b4a392e26.
