# v26: what codeanalyzer v25 found

1. Look once, then open both. `Make` looks for itself.
2. One set of names in the provider, asked by `Missing`, emptied of a name by `Setup`. A database knows the name it is found by, so
   `End` doesn't search. The connection that is only asked is `_connection`.
3. Each guard is broken again, since the code round it is new. The bench again, bytes too.
