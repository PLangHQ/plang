# security v15: run 9 (810b25ad1..d9a8ef156)

The brief's security points: 2 (two users, one file), 3 and 9 (what a build opens, and a database nobody checked), 12 (a
name in the llm's message), 17 and 18 (no row changed or lost by an id). Read the changed database and build code, probe
with throwaway C# tests, run semgrep.
