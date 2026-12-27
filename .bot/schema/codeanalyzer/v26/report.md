# v26: 70999e672, a type per kind of schema. PASS

No change in behaviour found. The list rows fix (163) is not pushed yet; it is the rest of this round.

## Same as the commit before

Run on 70999e672 and on its parent, outputs compared:

- Row kinds (list and dict, fresh, store, snapshot, twice), three levels of nested `then`, `$ref` under a `then`, the door
  probe, 300 random files, text rows, rows with properties: **identical**.
- **What a row holds:** the same slices at the same sizes in all 26 cases, one per level until asked. Bytes per row read and
  asked are within noise.
- Each override against the old class (`Open`, `Fields`, `Rule`, `All`, `Nullable`, `Unplaced`, `entry.Find` for the part
  function): the same.
- **The readers without the source's name:** a list or dict value is always captured as a slice of its own type, so its
  reader's source is itself. By reading, only an `error` or a `snapshot` read inline sees an outer slice, and a checked list
  of a schema can't hold one.

## Seen

- The one difference: `%x!type.schema%` errored before and errors now, naming the subclass
  (`app.type.schema.address.value.entry.this` for `app.type.schema.this`). `.name`, `.path`, `.property` answer as before.

## Two small ones, for the next commit in these files

- `schema.this.Written` (what a file said of each field) sits on the base, so every address carries it; by reading only a
  `written` one is asked. It belongs on `written` (check `whole/this.cs:457`, which prepends the schema itself).
- One thing has two names: the `address.value` is `value` in `entry` and `whole` in `make.Told`, where `whole` elsewhere is a
  type (`make.Settled`). `value` also reads as a value, which it isn't.

`make` for every shaped value: known (164).

## Verdict: PASS (156), to the tester; 163 to come
