# read-signature — coder

**Version:** v1. Plan: `.bot/read-signature/architect/plan/start.md` (decisions 1–3).

**What this is.** `read file 'config.plang', write to %config%`, then `%config!signature.identity%`, was empty until something
else had used `%config%`. Now it says who signed the file, right after the read.

**What was done**
- `PLang/app/type/item/variable/code/Property.cs`: when Data's own `Signature` holds nothing, the value itself is asked
  (`Fact`), and only for that name. Its history never is, so a changed value names nobody.
- `PLang/app/type/item/content/this.cs` `Fact`: a reference answers from the content it has decoded (`Decoded`, shared with
  every later use, so the nonce is counted once). Nothing lands on the variable. A read that fails is the ask's error.
- `PLang/app/type/item/file/this.cs` `Fact`: a file of another format than plang's isn't read to say it has none.
- `PLang/app/type/item/source.cs` `Fact`: raw characters aren't opened because somebody asked who signed them.
- Decision 4, in `Property.cs`: a property named `signature` came from whoever sent the value, so it never answers
  `!signature`, and `set %x!signature% = …` is refused (`VariableNotWritable`).
- `docs/modules/signing.md`, `doc/identity-and-signing.md`: the advice to use the value first is gone.

No new member anywhere; `data.Signature` is as it was.

**Tests:** `file/JustReadSignatureTests`, one in `signing/KeptSignatureTests`, `test/plan/read-signature` (3).

**Example**

```plang
- read file 'config.plang', write to %config%
- if %config!signature.identity% is %MyIdentity%, call Trusted
```

**Found, not touched** (all three are so today)
- `%c.count%` on an address just read fails ("%c% (a url) has no 'count'") until something has used the value; a file opens.
- `set %a% = "plain"`, then `set %a.lang% = "is"`: the property is lost, the write says it went well.
- `set %files% = [%config%]` opens the value and the row has no signature; `add %config% to %files%` keeps it.
