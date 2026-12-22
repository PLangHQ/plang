# codeanalyzer v93 — reviews 178 (bench), 180, 181, the 178/179 fixes, 150417383

Verdicts were sent to the architect by message as each finished. Mutations were announced and reverted; the tree ended clean.

## 178 bench (c315cfe15 vs 31492cf42, A B A B, request only)
Sub request 241 vs 241-243 KB; root 4027-4035 vs 4070-4078 KB (+45 KB, band ±120); held MB flat 2.1. No finding. Earlier verdict (FAIL, coder) stands closed by 5f16341f9.

## 180 (13b59160e): FAIL (coder), small
Bench (BENCH_REST=300, 37f3ccaf3 vs 13b59160e): sub request 241 -> 245 KB (band ±10), root 4079 -> 4080 KB, held flat. Clean.
Findings: `Pooling = Test == null` unpinned; `test?.Dispose()` unpinned; string key `file.Absolute`; explicit-interface cast at sqlite/this.cs:58; a throwing Lazy cached, and a late open after the node ended. Mutations dropping `_id`, the Session.Test condition and `&& Test == null` each red.

## 181 (17097d797): FAIL (coder), small
Pattern 11: `_word = facts.Word` at type birth reads `Paths` for every setting class. Birth bench (13b59160e vs 17097d797): sub 53 = 53 KB; root 2209 -> 2233/2238 KB (+24/+29, band ±25). Fix: load on first ask, re-bench root birth.
Flag: nothing guards a setting class at birth against an option named type/path/rows/teaching (`Get` answers `Type` first). `prose.Written` swallows an encode failure.
Mutations: no `Family._word ??` in `Face` -> 3 red; `OwnDescription` null -> 2 red.

## 5f16341f9 + af59578b2 (178/179 fixes): PASS
All findings closed. Red without their line: `copy._named` (ACopyWithAnotherOption...), the no-frame guard (AComposedRead_WithNoFrame...), the link branch of `Build` (ARecoverysActionThatFailsItsBuild...). Byte pin green (13/13). `Module[Name]!` unreachable: the reader refuses an unknown action (FormalInvalid). The tuple stays (architect).

## 150417383 (merge 976db7630): FAIL (coder), small
Findings 1-4 closed (Pooling pin, Dispose pin, path key, typed origin). The ended-while-opening tail (`if (!_ended) return name; held.Value.Dispose(); throw`) is unpinned: dropping it turns no test red. Pin by ending the node inside `open`. Other mutations red (TryRemove, top `_ended`, `test?.Dispose()`).

## Open
181 fixes and the 180 tail pin; re-bench root birth for 181. The coder's fix for the per-request +243 KB (PermissionDenied handler) is not yet reviewed.

## 57b9dadb3 + 77101e445 (merge 5696afdb7): FAIL (coder), small
Pins red without their line: the ended-while-opening tail, the shadowed-option refusal (Type, Path), `Written` throwing. The 181 findings are closed in code.
Birth bench (root): 13b59160e 2207/2213 KB vs 5696afdb7 2228/2233 KB (+21/+20, inside ±25); 17097d797 vs 57b9dadb3 only ~4 KB apart, so the lazy `Word` was not the main cost; the +20 KB is unexplained.
`_worded` duplicates `_list` (the list that made the type): gating `Word` on `Family._list is null` kept the surface golden and every suite green. Owner is `_list`; drop `_worded`, `_word` and `_wordRead`.
Flake (IdentityHandlerTests, Sqlite pool NRE): 8 forced sweeps (4 per commit, 5696afdb7 and 37f3ccaf3) show only the known Modules red; one ninth full run had 7 identity reds that pass alone (3 of 3). Real at about 1 in 9 under load; not attributed to 180 or older.
