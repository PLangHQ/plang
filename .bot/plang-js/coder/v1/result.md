# plang.js stage 1: result

## Question for the architect: may `number` get its own look in plang's writer?

Brief item 4 names the override and also says to stop if a public or virtual surface changes. It does: the surface golden (`surface_golden.txt`, under `class app.type.item.number.this`) gets one line, and the gate fails until it is re-pinned with the decision that approved it. So it is not built.

```csharp
// PLang/app/type/item/number/this.cs — the new line in the golden:
//   protected override Write(app.type.item.wire.kind.plang.Writer writer) : System.Threading.Tasks.ValueTask
protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.item.wire.kind.plang.Writer writer)
{
    if (IsSafe) return Write((global::app.type.format.IWriter)writer);
    writer.String(ToString());
    return default;
}

// whether JavaScript holds it exactly: a whole number to 2^53 - 1, a decimal of fifteen digits
private bool IsSafe => _value switch
{
    long n => n is >= -9007199254740991 and <= 9007199254740991,
    ulong n => n <= 9007199254740991,
    decimal n => (decimal)(double)n == n,   // .NET rounds the double to fifteen digits
    _ => true,                              // the rest fit, or are written as text already
};
```

Overriding an existing virtual, no new member. What comes with it:

1. **A large number in `properties` (`%x!size%`) would come back as a text.** `plang/writer.cs`, `EndRecord`, writes it with no type beside it, since a number's token says what it is; a text's token says text. It needs its record there. (By reading; a `biginteger` has this today.)
2. **What is signed and kept with a large number in it no longer matches its hash**, since plang writes the value again to check it. New rows are fine. The signature branch (bytes as sent) ends this.
3. **A `.pr` with a large literal** is written with it as text at its next build. Old ones still read.

**Without it nothing in stage 1 is wrong:** plang.js reads the digits itself and loses none, whether they arrive as a number or as text. It matters for any other reader that uses `JSON.parse`. The half that reads is built: `long` and `decimal` take a text.

## Names that differ from the tests' first contract

| Was | Is | Why |
|---|---|---|
| `new Reader().read(text, context)` | `app.type.plang.decode(text, context)` | C#: `app.type.list.Plang.Decode`; `data.reader` reads one layer only |
| `new Writer(context)`, `data.output(writer)`, `toString()` | `await app.type.plang.encode(data, context)`, a Data of the text | C#: `Plang.Encode` picks the signature layer, never `data.Output` |
| `user.sign(data)` | `user.identity.sign(data)` | C#: the identity signs |
| `signature.identity` | `await signature.identity.key()` | C#: an `Identity`, whose `Key` is its public key |
| `data.type.kind` | `data.type.kind.name` | C#: a kind is a type |
| `list.get(index)` | `list.at(index)` | C#: `At` |
| `String(item)` | `await item.letters(context)` | C#: `Letters`, never `ToString()` |

`encode` doesn't sign what is unsigned, as C#'s does: in the plan `app.goal[…].call(data)` signs.

## What in the plan needed a choice

- **`plang.js.targets` is imported by the console and `PLang.Tests.Wire` only**, not everywhere `os.targets` is: nothing else serves plang.js.
- **The compiler is kept once for the repo**, `obj/tsc/<version>/<platform>/`, not once per project (10 MB each).
- **The hash is npm's sha512.** All six match the archives they name. Only `linux-x64` has run.
- **A publish doesn't carry `js/plang`**, by reading: the target runs after a build, into its output. Stage 2 needs it.
- **A browser that refuses site data** signs with a key that lives as long as the page is open. v0.1 fell back to web storage, where a script can read the key.
- **`kind`s of a number aren't checked in the browser**: a `long` of `1.5` is read. plang refuses it.

## Gate

`./dev.sh full` on 0eda17149, machine planghost: Modules 7231 / 1 failed, Types 1311 / 0, Wire 785 / 0 (4 skipped, waiting on the signature branch), Data 978 / 0, Generator 207 / 0, Runtime 1679 / 0. plang tests: 567, 566 pass, 0 fail, 1 skipped.

- Red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too, with the same message.
- `ALink_IsLeftAsItIs` was red in the baseline and is green here; nothing on the branch touches it.
