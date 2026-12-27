# Plain json holds no rows: who relies on them today, and the shape

For 126 and 127. Nothing here is built. I switched rows off in plain json for one run of the whole gate, then took it out
again. "Run" is what that run showed; "read" is from the code.

## 1. Who relies on rows in plain json

**Nobody, but for one test.** With rows off, what turned red beside the rows still to be built:

| Red | Why |
|---|---|
| `Cut1_MarkersInsideJsonContent_StayContent` | json with `"@schema": "data"` inside, passed on as plang twice. The second write looks into it for a secret, and reading it is now refused (`ReservedKey`, 127). Before, it was made a Data there |
| `S519_…` with `@schema`, three | the row asks that such a dict comes back from a snapshot. 127 says there is no such dict. For the test designer |

Every `S520_…` row was green, and so were all my own (section 3).

| You asked about | What it reads | Needs rows? |
|---|---|---|
| a `.pr` | its reader has the `.pr` as its source | keeps them (run) |
| `app.pr` | plain json, but plain values only | no (run) |
| formal | its reader has the row it wrote as its source | keeps them (run) |
| the builder's llm answers | formal, or plain json | no (run: the builder's C# tests and the recorded llm tests; no live build was run) |
| `.json`, `.jsonl`, http, an llm's answer | `json.Parse` | no (run) |
| a page's or a window's message, `screen`, `browser` | `Json.Parse` of what the page sent | no (read) |
| a child process's line | plang's own format, signed | it isn't plain json; untouched |
| a parent and its sub app (`parent/this.cs`) | plain json both ways | no: it writes plain json with no types in it, so none come back today (read) |
| `Json.Parse` of a C# object | the same parse | no (run) |

A C# class with a member that is a list of Data (`reflection`'s `Rows`) reads each as a row because its class says so, not
because of the names in it. I leave that as it is.

## 2. The shape

**A row belongs to a source.** Every reader already says what it reads: `IReader.Source`. Plang's own reads all have one: the
row a value stands in, a slice captured from plang's form, the `.pr`, formal's literal. A read of plain json has none. So
the one who starts the read does say which format it is, already today.

- **`serializer/json.cs`, `Row`:** no source, no row. One condition. Every way in goes through it: a dict's entries, a list's
  rows, a typed list's rows.
- **`View.cs`, the snapshot's `Row`:** the snapshot's walk reads plang's own bytes and passes no source today. It passes one.
- **`@schema` in plain json** then goes to `dict.Set` as any name does, and that refuses it (`ReservedKey`), as 127 says.
- **No new member, and nothing on the serializer's surface.**

What I'd rather you knew: the rule turns on a null. If someone later reads plang's own bytes and forgets the source, types
are lost and a test turns red. If someone reads plain json and gives a source, the hole is open again, in silence. The rows
20, 20a and 20b are what guards that, one for each way in.

## 3. What makes plain in, plang out, read again hold (20b)

Run, 84 cases: seven shapes (`number`, `goal`, `variable`, `file`, `path`, `error`, a `dict` with a `schema`), each held
unread, after a field was read, declared a dict, and in a list; each sent as plang, kept in the store, and in a snapshot.

- **Read, then written:** the wire and the store write every entry of a dict as a row of its own. A sent field `type` is then
  itself inside a row, so the outer dict no longer has a row's shape. The snapshot writes entries bare, and there
  0869c5200 keeps the row around such a dict.
- **Unread:** the bytes are pasted, but under their own type, `{item, json}`. That type's kind reads them back, as plain json,
  with no source. So they hold no rows then either.
- **Unread and declared a dict** (`as dict`): the run says it holds in all three ways.

A signed plang answer from another app is untouched, as you said.

## 4. Seen on the way, not mine

`test/module/condition/if/ACheckOfWhatAValueIs_…` is red in the gate: `set %d% = %d% as text` on a date answers "Cannot bind a
date to text". It had no `.pr` at my last gate, and nothing here touches it (`text/this.cs`, `Create`).

## Questions

1. The shape: yes?
2. `Cut1_MarkersInsideJsonContent_…` asks for what 127 now refuses. Shall it say `ReservedKey`, as the test after it does for a
   `@schema` signature?
