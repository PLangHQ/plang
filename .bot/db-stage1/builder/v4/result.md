# Run 4: why the db steps don't build, and the fix

## What happens

`plang build` on the nine tests ends with `StepsBroken`. The writer's first answer is what the brief asks for, and
`step.Cover` (`PLang/app/goal/step/this.Validate.cs`) refuses it for two things:

1. **`Sql` "isn't in the step"** (lines 128-133). A `text` the answer writes must stand in the step's words, unless its
   property is `[Implied]`. SQL is written by the builder: `@id`, `id integer primary key`, `values (…)`, `instr(…)`.
2. **`1` is in the step but not in the answer** (lines 107-111), for `return 1`. `One=true` holds no `1`.

The retry then makes it worse, because the refusal says to leave out what the step doesn't give:

    first:  db.insert(Sql="insert into users(id, name) values (@id, @name)", Value={name: %name%})
    retry:  db.insert(Sql="insert into users(name) values (@name)", Value={name: %name%})
    first:  db.select(Sql="select * from users where id = @id", Value={id: %id%}, One=true)
    retry:  db.select(Sql="select * from users where id=@id", Value={id: %id%}, One=1)

I read the prompt of that goal (system, user, answer). I found nothing in it that is wrong or against this.

## The fix

- **Mine, committed:** with `return 1` the SQL also ends with `limit 1` (`os/system/modules/db/select.notes.md`, and the
  first example). Only the first row is read either way. It goes against the handoff's "no `limit 1`"; the brief doesn't
  say either way.
- **The coder's:** `[global::app.Attributes.Implied]` on `Sql` in `select.cs`, `insert.cs` and `create.cs`:

      [IsNotNull, global::app.Attributes.Implied]
      public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

  Run 5's actions with SQL need it too. What it gives up: a value the writer puts inside the SQL, instead of in
  `Value`, is not caught by this check. Nothing else at build checks SQL before run 6.

The failing test is any of the nine, e.g. `test/plan/db/module/db/insert/theidandtherowcomeback/Start.goal`.

## Measured (one uncached run each)

| | as the branch stands | with both changes |
|---|---|---|
| steps right on the first answer | 58 of 94 (db steps: 2 of 38) | 94 of 94 |
| `return 1` steps with `One=true` | - | 7 of 7, each with `limit 1` |
| the nine tests | not built | 9 pass |

The 2 that pass today are `select * from users, write to %users%`, whose SQL is the step's own words.

- The second column was built with a temporary `[Implied]` edit, reverted. Its `.pr` files are not committed.
- Some teaching examples are nearly the tests' own steps (the `users` create, the select by id), so the count
  flatters the teaching. Icelandic was not tried.
- I did not run the surface golden with `[Implied]` on.

## Also seen

`One=1` is reported as `failed to read %% as bool`: the message has `%%` where the value should be.
