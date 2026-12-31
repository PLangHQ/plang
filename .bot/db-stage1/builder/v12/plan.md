# builder v12: run 6, the build knows the tables

1. Build `select/WordsBecomeSql`, green.
2. Measure 20 English and 20 Icelandic steps (singular table name, comparison in words, a column under another word),
   uncached, in a throwaway app: right at first answer, right after the retry, stopped though it shouldn't.
3. `insert/ListAndForm`: `write to %ids%` and `write to %id%`, a step and an assert each.
4. Rebuild every goal in `test/` with a db step, `--build.setting.cache=skip`; read `table` against point 19.
5. Count the warnings 14 to 16 on right steps.
6. A wrong step: read the whole prompt before any teaching.
7. `plang --test`, summary, verdict, report, push.
