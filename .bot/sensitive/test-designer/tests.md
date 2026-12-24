# sensitive — the tests

C# in `PLang.Tests/Modules/App/Modules/sensitive/` (`./dev.sh test Sensitive`). Each carries `[Category]`: `0`, `1a`, `1b`.
All reds fail on the behaviour (read one by one), none on setup.

## Stage 0 — `SensitiveUnreadTests` (53: 29 red, 24 green)

A value saved in the store, read back, `%kept%` written before anything opened it (and with only the outer value opened).
By itself, a dict, a dict in a dict, a list.

| Row | Test | Seen red |
|---|---|---|
| written for others, plang format: `****` | `WrittenForOthers_InPlang_ShowsTheMask` | yes, 7 of 8 |
| written for others, json: `****` | `WrittenForOthers_InJson_ShowsTheMask` | yes, 7 of 8 |
| debug: `****` | `Debug_ShowsTheMask` | yes, 7 of 8 |
| snapshot: left out | `ASnapshot_LeavesItOut` | yes, 7 of 8 |
| formal, a bare secret: `****` | `ABareSecret_WrittenInFormal_IsTheMask` | yes |
| `write out %kept%`: `****` | `WriteOut_ShowsTheMask` | **green today** |
| written back into the store: characters kept | `WrittenBackIntoTheStore_TheCharactersAreKept` | green, stays |
| received message passed on unread: same bytes, verifies | `AReceivedMessage_PassedOnUnread_IsByteForByte_AndVerifies` | green, stays |
| signed for others, stored, read back, sent on: verifies | `AValueSignedForOthers_KeptInTheStore_AndSentOn_StillVerifies` | green, stays (**a text only**, see below) |

## 1a and 1b

| Row | Test (class) | Stage | Seen red |
|---|---|---|---|
| `hash %password%` = hash of the text; two secrets differ | `ASecretsHash_…`, `TwoSecrets_HaveTwoHashes` (Hash) | 1a | yes |
| `verify` right one only; against a text's hash; an old hash of `****` stops | `Verify_…`, `AHashOfTheMask_…` (Hash) | 1a | yes (the right password: green) |
| the field hashed by itself | `TheSecretField_…` (Hash) | 1a | yes |
| `==` / `!=` two secrets, a secret and a text, exact case | `TwoSecrets_…`, `ASecretAndAText_…` (Compare) | 1a | yes (the unequal rows: green) |
| `assert equals` of the same answer twice | `AssertEquals_…` (Compare) | 1a | yes |
| a list contains an equal one (`contains`, `in`, `list.contains`) | `AListOfSecrets_…` (Compare) | 1a | yes (unequal rows: green) |
| `%password% contains`, `notcontains`, `"123" in %password%` stops | `ASecret_ContainsNothingItSays` (Compare) | 1a | yes |
| no order | `ASecret_HasNoOrder` (Compare) | 1a | green, stays |
| number and list `startswith` / `contains` as today | `ANumberAndAList_…` (Compare) | 1a | green, stays |
| errors, `write out`, debug show `****`; `is empty` | Shown, `AFailedAssert_ShowsTheMask` | 1a | green, stays |
| `startswith`/`endswith` with a secret; a secret on `contains`' right side | `ASecret_IsAskedNothingAboutItsLetters` (Compare) | 1b | yes |
| a dict or list holding one doesn't hash or verify, names the field | `HashingAValue…`, `VerifyingAValue…` (Hash) | 1b | yes |
| `sign` of a secret, or a value holding one (rows, properties) stops | `Sign_…` (Sign) | 1b | yes |
| what plang signs on send covers `****` | `AValueThatIsOnlyShown_…` (Sign) | 1b | green, stays |
| a signed message with the secret altered is refused | `ASignedMessage_WhoseSecretWasAltered_IsRefused` (Sign) | 1b | green, stays |

Constant time and "nor how long it is" have no test. The llm key in a request is `llm.MissingKeyTests`.

## Goal tests — `test/plan/sensitive/`

Verify, asked twice, `contains` (1a), a dict that stops (1b). **Not built, so never run:** `plang build` asks for a
decider key even for formal steps.

## Found out: a signed secret saved in the store

- Signed by the store's own write (no `sign` step): reads back; changed by hand it is refused (`DataHashMismatch`).
- Signed by the `sign` step, then saved: refused on read, untouched too (`DataHashMismatch`).
- The second is not about secrets: a plain dict `{"total": 5}` signed by `sign` and saved is refused too. It was signed
  as written for others; the store writes its rows with their names. A signed text reads back.
