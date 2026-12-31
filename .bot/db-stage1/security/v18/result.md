# security v18: run 11. PASS

Code judged: d5fbe0d91. No critical, high or medium open.

## 20 (medium): fixed
A name the step doesn't hold now stops the build (`goal/step/this.Validate.cs`, `Texts`). My v17 case
(`delete from notes where id=%id%` answered `Source="data"`) is refused, and so is `users/5` for `users/%user.id%`.

## 22 (low, new): a name that is a piece of the step's words still passes
The check is `Text.Contains(name, ignoring case)`. Probed with a throwaway test (removed), sources `shop`, `stock`, `sale`:

| Step | Answer's `Source` | Build |
|---|---|---|
| `select price from sale, in data source stock` | `data` (from "data source") | passes |
| `select price from sale in the database` | `data` | passes |
| `select price from sale in the workshop` | `shop` | passes |
| `select price from sale` | `sale` | passes |

Only the llm's answer is at fault here, and only the teaching stops it: the step then runs on another database, with no
word, if that one has the same table. A whole-word match closes `database` and `workshop`; `data source` and a source
named as a table are left. Backlog.

## 3: encrypted and outside values
- A value `encrypt` made with a password, read back from a `.plang` file, inserted by itself, in a dict and in a list:
  `ValueRefused` each time, nothing saved (probed). The coder's `ValueInTests` hold the app-key cases.
- `IsClosed` asks `encryption.@this`, the base of all three parts (secret, xwing, password).
- `View.Send.Judge` and the secret check still come first, for a value and for a list. `Form`'s `RawBytes` is only
  asked of non-leaf values (image), so no secret takes that way.
- A value with no text of its own stops the step: it fails closed.
- From outside: characters like `%user.id%` are saved as they are, and a `variable` in what somebody sent is refused
  (tests read, not rerun apart from the gate's report).
- A signature isn't kept by a database column: what is selected back is unsigned characters. Nothing believes it.

## The merge
`module/db` differs from run 10 only by `statement/this.cs`, so the permission gate is asked as before. runtime2's
`path` changes (Exists, a `directory` accepted as a path) open nothing.

## Not checked
- A closed value held by a record that isn't a list, dict or form: `IsClosed` doesn't walk it (by reading; not probed).
- I didn't rerun the full gate or the live llm tests. Semgrep: no finding in the db module or the files of 058e502de.
