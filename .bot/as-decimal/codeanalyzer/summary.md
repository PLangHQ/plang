# as-decimal — codeanalyzer

**Version:** v2, at b183cc442. **Verdict: PASS.**

**What this is.** `as` gives the kind it names or an error saying why not, and a decimal wins over a double.

**v1 (FAIL)** found a typed list, a hash and a path keeping their old kind under `as`, and two decimals of one written
number. **v2:** fixed and tested; `path` stays by the architect's decision 16.

```csharp
if (value is @this<T> already && (type?.Element is not { kind.IsEmpty: false } || already.Type.Is(type))) return already;
```

**Not blocking:** an unknown hash kind over a digest with no algorithm says `a  hash can't be made a md5 hash`.

**Next:** `./dev.sh full` on the last commit (coder).
