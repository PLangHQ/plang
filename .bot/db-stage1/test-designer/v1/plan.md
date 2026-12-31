# Tests for stage 1 of the database module (brief: ../../architect/plan/brief-tests.md)

1. Plang rows 1 to 16d in `test/plan/db/`: each a small app (its own `Setup.goal`) run by one `.test.goal`.
2. C# `table` rows with real assertions, since the type is there.
3. The other C# rows as named stubs: the module's types don't exist, and a test that named them would not compile.
