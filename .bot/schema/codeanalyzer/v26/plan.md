# v26 plan: review 70999e672 (a type per kind of schema, 156)

A rework with no change in behaviour, so: the same probes on it and on the commit before, outputs compared (row kinds,
nesting, `$ref`, a 40-step door probe, 300 random files, text rows, rows with properties, what a row holds, what a program
reads of `%x!type.schema%`). Then each overridden member against the old single class.

Waiting: the list rows fix (163), in the same round.
