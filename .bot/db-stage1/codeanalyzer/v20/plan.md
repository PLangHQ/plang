# codeanalyzer v20: run 7, data sources in a running program

(Written at the end of the session: the command that was to write it first was refused by a hook, and I didn't notice.)

Code judged: fc918dceb (production in a270da138). Diff against 34c4702d1.

1. Read the brief, the plan's "Data sources" and "Setup is written", the decisions for this run.
2. Read whole: module/db/source/, db/code/Sqlite.cs and sqlite/, goal/setup/, call/this.cs; the rest of the diff.
3. Passes: OBP (patterns, smells, locked-surface list), simplification, readability, behaviour, root cause, deletion.
4. Probes in C# for what reading can't settle (announced, removed).
5. Bench: the parts db and request against the parent's code, side by side (A B A B); rows for a user's database.
