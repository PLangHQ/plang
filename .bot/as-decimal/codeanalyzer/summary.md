# as-decimal — codeanalyzer

**Version:** v1, at 10f4bb937 against runtime2 11cb7c7a9. **Verdict: FAIL → coder.**

**What this is.** `as` gives the kind it names or an error saying why not, and a decimal wins over a double.

**What was found** (details and tried fixes in `v1/report.md`)
1. `list<T>.Create` hands a list back whatever row kind is asked: `list of int as list of decimal` stays int, silently.
2. `number.Clr(decimal)` uses the written digits, `ToDecimal()` (arithmetic) does not: the result depends on step order.
3. `hash.Create` and `path.Create` return the old value for another kind.

```csharp
if (value is @this<T> already && (type?.Element is not { kind.IsEmpty: false } || already.Type.Is(type))) return already;
```

**Not blocking:** reading a row of an int or decimal list from json costs +520 B and ~0.6 µs (decision 13); two
surviving mutations; the "same kind?" question already has members; one shape for the mix.

**Next:** coder fixes 1–3, then `./dev.sh full` once the builder has built the three tests.
