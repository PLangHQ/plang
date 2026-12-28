# own-names: what plang says about a value comes first

**Status:** planned 2026-12-28. Ingi: "Ok", to this small branch before `option-read`. And on the order: "it should read the class properties first then the dict". The lighter way: tests first, one review at the end, and security tries to break it, since the values come from outside.

## Why

A value carries `properties` (`%answer!cost%`), and they come with it from whoever sent it. When a step asks `!` for something, plang looks in them first. So a sender can answer for plang.

On `read-signature` that was fixed for `!signature`. Security ran the same trick on `!type`, `!success`, `!name` and `!path`, and it works there.

Close to it, in the same code: a property a step writes itself can be lost without a word.

## What the developer sees

**1. A sender's property never stands in for plang.** Bob signs a file whose properties say `path: "/data/order.plang"`:

```plang
- read file 'inbox/order.plang', write to %order%
- write out %order.total%
- write out %order!path%
```

- **Today:** `/data/order.plang`, what Bob wrote. Without the second step it's the real place, so the answer also depends on what an unrelated step did.
- **After:** `/inbox/order.plang`, always.

`%answer!cost%`, `%report!format%` and every other name plang has no answer for work as they do today.

**2. A `set` on a name plang answers is refused.** `set %order!path% = "x"` is an error naming `path`. Today it's written and read back, and after part 1 it could never be read.

**3. A property on a text or a number is kept.**

```plang
- set %name% = "Ingi"
- set %name.lang% = "is"
- write out %name.lang%
```

- **Today:** the third step stops, there is no `lang`. The second said it went well.
- **After:** `is`.

**4. A property written on a file just read counts as a change.** After `read file 'config.plang', write to %config%` and `set %config!note% = "x"`, `%config!signature%` is empty: nobody signed the note. Today it names the signer when nothing had used `%config%` before the `set`.

## How it is now

- **The read:** `Property.Start` (`PLang/app/type/item/variable/code/Property.cs`) asks `Properties`, then Data's own members, then the value's facts, then the facts of what it came from (its history). A file's own properties land on the variable when it's opened (`data.Carry`), which is why the answer changes with a use.
- **The write:** `Rebind` (`PLang/app/type/item/variable/code/this.cs`) copies the variable's Data, writes on the copy, and hands it back. When the write opened the value, the copy holds another item than the variable does, and only the item is handed back (`Variable.Replace(Root.Name, held, next.Peek())`). What was put beside it stays on the copy. When both hold the same item, everything is handed back (`held.Carry(next)`).

## The change

**The read: the order turns.** Data's own members, the value's facts, the facts of what it came from, and the properties last. The first that has an answer is the answer. A member that holds nothing has none, so the properties are asked then. That's what keeps `%run!error%`: `terminal` keeps what a program wrote as an error in a property `Error`, and the result has no error of its own. `!signature` stays as `read-signature` made it: the properties are never asked, also when there is no signature.

What has to hold:

1. **`%answer!cost%` doesn't open the answer.** A raw value's `Fact` opens it for any name (`source.Fact`), so asking the facts before the properties would open every llm answer whose cost is read, and one that doesn't parse would fail there. It has to read as today: unopened.
2. **The same answer before and after a use**, for every name plang answers.
3. **No list of names.** A member that Data gets next year is covered the day it's born.

**The set.** It asks what the read asks: if plang has an answer for the name now, the write is refused as `set %x!signature%` is, with the same key.

**The write: the variable's own value is opened first,** as any use opens it. Then the copy holds the same item, and what stands beside it goes back with it. That's parts 3 and 4 in one place: the signature lands on the variable when its value is opened, and the write that follows drops it. A value that can't be opened is the write's own error.

No new member on a locked surface. If it can't be done without one, that comes to me first.

## Tests

Seen red first, unless marked.

| # | Behaviour | Where |
|---|---|---|
| 1 | A signed file with properties `path`, `type`, `success`, `name`, `size` and `kind`: each `!` says what plang says, before and after a use | C#. A plang step can't write such a file after part 2 |
| 2 | The same as a message between actors: `!type`, `!success`, `!name` | C# |
| 3 | Every public member of Data that holds something wins over a property of its name, walked by reflection, so a new member is in it from its first day | C# |
| 4 | `%answer!cost%` on a raw answer that doesn't parse: the cost, and the answer isn't opened | C#, green today |
| 5 | `%run!error%` is what the program wrote | the test on `read-signature`, green today |
| 6 | `set %order!path% = "x"` on a read file is refused, and nothing is written | plang, `test/plan/own-names/app/data/APlangNameIsNotWritten.test.goal`; the other names in C# |
| 7 | `set %x!note%`, `%x!cost%` and the like are written and read, as today | the tests in `test/app/data`, green today |
| 8 | A property on a text and on a number, set once and read | plang, `test/plan/own-names/app/variable/APropertyOnAText_IsKept.test.goal`, and `…OnANumber…` |
| 9 | The same, then copied (`set %again% = %name%`) and put in a list | C# |
| 10 | `!note` on a file just read, and `!note` and then a use: `!signature` is empty in both | plang, `test/plan/own-names/app/type/file/ANoteOnAFile_NamesNobody.test.goal`; the second in C# |
| 11 | Two writes at once on a text, each with its own property: both are there after | C# |
| 12 | A read of a field and a `!` read cost the bytes they cost today | the pins that are there |

`test/plan/own-names/start.goal` lists 6, 8 and 10. They're written in words and built by the builder.

## Docs

`Documentation/v0.2/variables.md` (the `.` and `!` table, and "Writing Properties"), `doc/variables.md` (the write with `!`), and `Properties.cs`'s own summary, which says any key works.

## Not in this branch

- **`Properties` as a list of its own** (`data.property.list` in the backlog), whether it can be written after birth, and whether `%name%` becomes a dict when `%name.lang%` is set. Ingi is thinking that through; this keeps today's rule and makes it work.
- **`llm.query` going on from an earlier answer:** it takes `Messages` and `Schema` from that answer's properties, so an answer from outside brings its own conversation. In the backlog.
- **`remove %config.a%`**, which says it went well and removes nothing. In the backlog.
