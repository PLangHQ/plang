# v38: events on tables

Point 8 of `architect/plan/brief-events.md`. Code `9413053d70`, diff from my last pass `bda72a611` (the events: v40–v42
and builder v19).

1. Read the events' C#, the door in `module`, `on.event`, the table and row changes, the teaching.
2. Probe what the read suspects, with a throwaway C# test, removed after.
3. The db part of the bench, on planghost, and A/B against `8cb852d8a` (before the events).
