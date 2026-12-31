# security v19: events on tables (point 9, and the second run's question)
Read the diff 59fb55f39..08506d104 (db module, module door, table old rows, on.event). Probe with temporary C# tests
(removed, never committed): ways round before delete / before update, replace inside a before-delete goal,
type-bound events, invalid text. Read for cross-user rows. Semgrep.
