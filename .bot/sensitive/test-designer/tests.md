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

A secret saved in a setting, read in the next run and sent on unread — `SensitiveSettingTests` (12, all red), for
`%!terminal.setting.environment%` and `%!http.request.setting.defaultheaders%`:
`file.save` json and plang (`SavedToAFile_…`), an http body json and plang (`SentAsABody_…`), the debug view
(`InDebug_…`), a snapshot (`InASnapshot_…`). `--debug` itself is not run; its view is what is pinned.

## 1a, the hidden secret and the mask's hash — `SensitiveHiddenTests`

| Row | Test | Seen red |
|---|---|---|
| `hash`, `verify` of a hidden secret stop, also after a save and a read | `HashAndVerify_OfAHiddenSecret_Stop` | yes |
| `==` / `!=` with it on either side stops and says `****`; two of them too | `Equals_…`, `TwoHiddenSecrets_…` | yes |
| `verify` against the mask's own hash (quoted or not, keccak256 and sha256, text or secret) stops | `Verify_AgainstTheMasksOwnHash_Stops` | yes |
| relayed or shown it is still `****`; `is empty` is false | `AHiddenSecret_RelayedOrShown_…`, `AHiddenSecret_IsNotEmpty` | green, stays |
| 1b: inside a received dict it stops `hash` and `sign`, opened or not | `SensitiveSignTests.AReceivedDict_WithAHiddenSecret_Stops` | yes |

## 1d — `SensitiveBuiltTextTests` (13: 9 red)

| Row | Test | Seen red |
|---|---|---|
| `hash "%salt%%password%"` = hash of the whole text; differs for two passwords | `ASaltedPasswordsHash_…`, `ASaltedHash_Differs…` | yes |
| `verify` true for the right one only | `Verify_ASaltedPassword_…` | yes (the wrong guess: green) |
| `==` reads it whole | `ABuiltText_IsEqualByItsWholeCharacters` | yes (other case: green) |
| `write out` shows only the secret piece as `****` | `WriteOut_ShowsOnlyTheSecretPiece_AsTheMask` | green, stays |
| `"Got %form%"`, a secret in the form, stops when used | `ATextBuiltFromAValueHoldingOne_…` | yes |
| a step that takes a text never gets `****` (stops; from stage 2 sends the characters) | `AStepThatTakesAText_…` (an http url) | yes |
| what only shows prints a built text piece by piece (26): `throw`'s message and fix suggestion, `ask`'s question | `AMessageThatOnlyShows_…`, `AThrowsFixSuggestion_…`, `AQuestionAsked_…` | green, stays |
| the same for an assert's message, also a plain `"for %name%"` | `AMessageThatOnlyShows_…` (assert rows) | yes: both print the reference unfilled today |
| a secret that contains the mask is hidden: `hash`, `==` stop (27) | `SensitiveHiddenTests.ASecretThatContainsTheMask_…` | yes |

## 1c — `SensitiveKeyTests` (11: 8 red)

| Row | Test | Seen red |
|---|---|---|
| writing out the llm or decider key, alone or in a text: `****` | `WritingOutAKey_…`, `AKeyInAText_…` | yes |
| `set` from a secret keeps the characters (today refused: no textual form) | `AKeySetFromASecret_…` | yes |
| a key saved earlier as a text still works and shows `****` | `AKeySavedEarlierAsAText_…` | yes (on the showing) |
| a saved `****` counts as none: the user is asked | `AKeyOfTheMask_…` | yes |
| an identity's private key is a secret | `AnIdentitysPrivateKey_IsASecret` | yes |
| a request carries the real key; the setting written whole has no key | `ARequest_CarriesTheRealKey`, `TheSettingWrittenWhole_HasNoKey` | green, stays |

## Stage 2 — `SensitiveSentTests` (42: 40 red)

| Row | Test | Seen red |
|---|---|---|
| http: a named secret in the url, query, header, body, form goes out as its characters | `ARequest_NamingTheSecret_…` | yes |
| http: a value holding one stops, names the field, nothing sent | `ARequest_OfAValueHoldingOne_…` | yes |
| `%response!Url%`, `!RequestHeaders%`, a refused request's error: no characters | `WhatIsKeptOfARequest_…`, `ARefusedRequest_…` | red only on what is sent; the mask on what is kept is already so |
| `file.save`: named goes out; holding stops, no file | `AFile_…` | yes |
| terminal: parameter, environment, input, a sent line; holding stops, not started | `AProgram…`, `ALineSentToARunningProgram_…` | yes |
| a program not found: the error holds no secret | `AProgramThatIsNotFound_…` | green, stays |
| llm message: named goes out; a text built from a holder stops | `AMessageToAnLlm_…` | yes |
| a test's saved answers hold `****` and are found again | `ATestsSavedAnswers_…` | green, stays |

Left out: a secret sent to another plang app (the coder reads it first). A dict or list as an llm message's content
fails today with `%onstream% holds a null`, secret or not, so that row has no test.

Reworded so they hold at every stage: `SensitiveSettingTests` (the mask, or a stop; never the characters) and
`SensitiveBuiltTextTests.…NeverGetsTheMask` (stops until stage 2, then sends the characters).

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

## Stage 2, decisions 43-53 (2026-12-24)

`Sensitive` runs 328, 71 red.

| Decision | Tests | Red |
|---|---|---|
| 51 named in a body; inside something bigger names `form.password` | `ARequest_NamingTheSecret_…` (had), `ASecretInsideSomethingBigger_…` | yes |
| 53 default headers, terminal environment setting; a step's own `%headers%` stops | `ADefaultHeader_…`, `ATerminalSettingsSecret_…`, `AStepsOwnHeaders_…` | yes |
| 45 `archive.pack`, a window's page, a call to the parent | `SensitiveLeavingTests` | yes; a call with no secret is green |
| 20 `file.save` to a url | `AUrlSaved_…` | yes |
| 46 a received secret in a dict nobody opened | `AReceivedDict_…` | yes: the characters go out to both today |
| 47 plang to plang | `ASecretSentToAPlang_…`, `ASecretChangedOnTheWay_…` | yes, both at the send |
| 41, 49 an llm is shown `****`; what is kept too | `AMessageToAnLlm_IsShownTheMask`, `WhatIsKeptOfAMessage_…` | yes |

- The two older llm rows said an llm gets the characters, or stops. Decision 41 reversed both; they are rewritten.
- The llm rows fail today as `%onstream% holds a null` (decision 50); a plain content in the same setup succeeds.
- Window rows take 30 s each while red (the window is never shown). `window.post` reports `%browser% holds a null`, decision 50 again, for `Browser`.
- 45's four directions: only a call going up is tested. A parent calling its child runs the same `parent.Run`. The two
  answers are composed outside C# or need a screen (`display.Called`), so they have no test.

Constant time and "nor how long it is" have no test. The llm key in a request is `llm.MissingKeyTests`.

## Goal tests — `test/plan/sensitive/`

Verify, asked twice, `contains` (1a), a dict that stops (1b). **Not built, so never run:** `plang build` asks for a
decider key even for formal steps.

## Found out: a signed secret saved in the store

- Signed by the store's own write (no `sign` step): reads back; changed by hand it is refused (`DataHashMismatch`).
- Signed by the `sign` step, then saved: refused on read, untouched too (`DataHashMismatch`).
- The second is not about secrets: a plain dict `{"total": 5}` signed by `sign` and saved is refused too. It was signed
  as written for others; the store writes its rows with their names. A signed text reads back.
