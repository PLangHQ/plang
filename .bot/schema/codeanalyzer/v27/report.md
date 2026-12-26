# v27: c0fcec0bd, a typed list makes each row as its rows' type (163). FAIL

## 1. The goal listing's `visibility` setting can't be read once a program sets it (new in this commit)

```
- set %!app.goal.list.setting.visibility% = ["private"]
- set %z% = "<%!app.goal.list.setting.visibility%>"
```

| | c0fcec0bd | the commit before |
|---|---|---|
| the list | `choice<Visibility> is parsed against choice, which is no closed set` | `["Private"]` |
| row 0 | `ServiceError InvalidOperationException`, same message | `Private` |
| the whole setting | the same error | `{"os":true,"visibility":["Private"],...}` |

- **Where:** `type/item/list/this.Generic.cs:103` now hands `Type.Element` on. For a `list<choice<V>>` that type is named
  `choice<visibility>` as one word, with an empty kind (C# probe: `element type choice<visibility>/`), where the app's
  type is `{choice, visibility}`. `choice.Parse` (`type/item/choice/this.cs:82`) asks `type.kind` for the set and throws.
  Before, the null type fell back to the app's own (`choice/this.cs:109`).
- **The producer** is the list's element type, built from `NameOf(typeof(T))` (`this.Generic.cs:76`), not the row's
  birth: a glued name where the type should be the app's for `T`. I haven't tried a fix.
- **Why the gate is green:** `SettingRowTests.Row_TypedListOfChoices_IsReadBack` saves rows that are already choices. Only
  a text row goes through `Element`. Row 41's eleven types have no choice.
- The only `list<choice<…>>` in C# is this one (`goal/list/setting/this.cs:20`). `goal.list.all` itself compares slots as
  text and never reads a row, so it still lists right.

## 2. A row lowered to C# is still the text (from 49ae60442, this branch)

`this.Generic.cs:114`, `Lower`: it makes a `T` only from a slot that is already an `item`, and without the rows' type. A list
written in a step holds CLR strings, so:

- `list<datetime>`, `list<guid>`, `list<duration>` lowered to `List<DateTimeOffset>`, `List<Guid>`, `List<TimeSpan>` throw
  `cannot lower a String into …`;
- lowered to `List<object>`, a row is a `String` where the value alone is a `TimeSpan`, `Int64` (size), `Guid`, `DateOnly`.

Its doc says "a row lowers as the T it is read as". No action declares such a list today (only `list<tag>` and the setting),
so nothing running is wrong. It is the second place a row is born, and it got neither the type nor the raw slot.

## Holds

- Each of 18 row types (number's four kinds, duration and size's two, text, path, datetime, date, time, guid, culture, tag,
  list, dict): fresh, after the store in another app, after a snapshot, twice: the same, and `!type` as the value alone.
- `list of binary` and `list of base64` take their text now; before they refused it.
- **Saved by a build before d7a2e2640** (2f800c843 wrote, the tip read): the tip reads each as that build read its own.
  Numbers, durations, sizes, text, path, list, dict come back. datetime, date, time, guid, culture and tag don't, on either
  build (`DataHashMismatch` from the store, a parse error from a snapshot): that build saved rows that were errors. So
  nothing readable before is unreadable now.
- **The `.pr` files** (os and test) hold lists of action, message, test, error, path, `order.schema.json` and a dict of
  number. None of their `Create`s reads the type, so what they answer is unchanged.
- Not probed: a sub app.

## Older, seen on both builds

- `as list of file`, `url`, `directory` refuse `"a.txt"` ("is no file: the list holds only those").
- `as list of choice/loglevel`: the raw .NET error of v25.

## Verdict: FAIL (finding 1), to the coder
