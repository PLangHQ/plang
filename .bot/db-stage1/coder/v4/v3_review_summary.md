# The tester on v3 (28c9a0c59): fail, tests only

The code holds and no source change is asked. Broken on purpose, these parts of run 1 left every test green:

1. The connection's settings: extensions, `trusted_schema`, the value limit.
2. The allow lists: `select` reading temp, `create` inserting anywhere, `query` with no pragmas, `load_extension` as plain.
3. A list joining a table (`Admit(list)`).
4. `!column` alone and `!random`.
5. A column of a table with no rows.
6. `!count` on a file that can't be read.
7. No `coder/baseline-failures.txt`.

Codeanalyzer and security passed. Security's three findings are run 2's and the events'.
