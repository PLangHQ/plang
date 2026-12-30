# Run 3: `row`, and a table that keeps values alone

Patterns followed: *a type per kind, decided at birth* (a row is a type, not a dict with a flag), *the value answers*
(`Fields` and `Rows` say what a row is made of), *one door* (every row that is put in a table is laid out in one place),
*the first asker loads it* (the `row` is made at the ask).

## Shape

- **`table/column/list`**: a table's columns, in order, never changed. It has each column (name and type), where each name
  stands (`_index`, which every row shares), and makes a `row` from an array of values. A column more answers new columns.
  It takes the place of the maker of rows. A name is there once, capitals aside.
- **`table/row`** is `[PlangType("row")]`, on `dict`. Made of the columns and an array, through the constructor from 102.
  Overrides `Get`, `Fact`, `Set`, `Child`, `Copy`, `Clone`. `dict` loses the word `sealed`.
- **`table`** keeps arrays. `list` gets private seams (`private protected`), none of them public:
  - `Read(slot)`: a slot as it leaves the list. A list answers the slot, a table the `row` made of it. Used by `Items`, `At`,
    `Stored` and `Slots`.
  - `Lent`: the rows as another list takes them (`Joined`, and a list tagged as `list<T>`).
  - `Taking(slot)`, `Taking(list)`: what the list is, and the slot as it keeps it, before it's put in. A table answers one with the
    columns the rows bring, and the arrays.
- What is put in is opened through `Rows(context)`, so it needs a context: a `data` has its own, and the list steps hand
  theirs on.

## Steps

1. Bench: `foreach` over 100,000 rows twice, `sort` of a csv; the numbers before.
2. The parts of a select of one row, measured.
3. The type, the table's storage, the reader of a row, the csv reader, the select.
4. What a select of one row makes for nothing, taken away. `column_text` alone for a text.
5. C# tests, and the goals in `test/plan/db/app/type/table/row/` with their lines in the index.
6. The numbers after. The storage stays only if the table is clearly lighter and nothing is slower.
7. Mutations, `./dev.sh full`, the summary.
