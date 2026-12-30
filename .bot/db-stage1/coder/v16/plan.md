# v16: the review of run 5

1. `statement.Bind(rows, isNew, context)`, which gives what is the same for all rows, runs once before any row, also for an
   empty list. There a `Field` name the SQL lacks stops the step: `FieldUnread`, naming it. Test first, seen red: insert,
   upsert and update, each with a list, a form and an empty list.
2. A connection's handle is made with the ids' counter already, so it answers `id`, and `Run` takes no counter at all.
   `Field: var field`.
3. The field's text is kept beside its code.
4. A new row's id is always a `data`, plang's own too.
5. `Empty(context, work)`: does work with an empty database in memory. Create and Alter both use it.

No locked surface changes. An unused key in `Value` stays as it is until the architect says.
