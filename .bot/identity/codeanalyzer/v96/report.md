# v96 — 7f759f32b (the coder's fixes for v95)

Verdict: **PASS.** Nothing found that blocks the tester.

1. **Duration read, short and iso, read whole.** A part is made from its ticks (`amount × ticks per unit`, `FromTicks((long)ticks)`), refused when one part's ticks reach `MaxValue.Ticks` or when the sum would pass it. Does a text that read before read differently? Probe (throwaway, deleted): 20,000 short texts (`0.1s`…`4.0s` stepwise, random amounts of 0 to 7 decimals in each of ms, s, m, h, d) compared tick for tick against `TimeSpan.From*` as the old code made them: **0 differ**. Largest that fits: `10000000d` and `P10000000D` read (pinned). A huge or infinite amount (`double.Parse` gives ∞) is ≥ MaxValue, so null. Negative: the magnitude is checked, then `-span`; the sign never decides. iso not probed; its parts use the same formulas, read by eye.
2. **The pins, by mutation** (announced, reverted, tree clean):
   - the sum check dropped in both files → `ALengthLongerThanASpanHolds_IsRefused(10000000d 10000000d)` and `(P10000000DT240000000H)` red;
   - the per-part check dropped in both → `(99999999d)` and `(P99999999D)` red.
   Each check has its own pins, one per standard.
3. **The permission cases:** `ASecondAnswerThatIsntY` (maybe, yes, empty) refuses with PermissionDenied 403 and nothing given; `AnLlmThatCantSay` pins the 500 (HttpError), the empty answer (DurationParseFailed) and no key (MissingLlmKey, no query sent), each nothing given; `ALengthLongerThanASpanHolds_FailsWithTheEndsError` pins 99999999d → DurationParseFailed. The "empty answer" arm's own comment says it is red when Sign takes an end that doesn't read as no end, so it holds 188's rule. I did not mutate the `.pr` (the hook forbids it).

## Nit (not blocking)
The per-part check, the sum check and `FromTicks` are written twice, in `short/this.cs` (`Read`) and `iso/this.cs` (`Parse`): the same three lines of one rule. A `protected static` on the abstract duration (not a public member, so not the locked surface) would hold them once. Left to the architect.

No bench: a duration's read is not on the birth or request path.
