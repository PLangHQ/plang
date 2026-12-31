# coder v9: result

Commits: `2774ad568` (A1 to A5), `95f4d2bc3` (merge of `origin/runtime2` at `c37cb067b`, and its wire).

## The auditor's findings
| | What changed | Test, red on the old scripts |
|---|---|---|
| A1, A2 | `screen/element/this.ts` calls the DOM's own members on the node, and the node is protected | `AnInputsName_StandsInNoOnesWay`, `AForm_IsWrittenTo_AndReplacedByItsId_WhateverItsInputsAreNamed` |
| A3 | `channel/type/message/this.ts` refuses another protocol or origin (`NotThisSite`, 403) before it signs | `AnAddressThatIsNotThisSites_IsRefused_BeforeAnythingIsSigned` (data:, blob:, another site) |
| A4 | tests only | `WhatThePagePrevents_IsNotSent`, `ALastLine_ThatEndsWithNoNewline_IsShown`, each red with its rule taken away |
| A5 | `type/item/call/goal/this.ts` | `ACallOfAGoal_WithNoInput_IsAGet` |

## runtime2's wire
Two text conflicts, both in records (`backlog.md`, `Tools/Bench/record.md`): both sides kept. No `.pr` was changed by hand.

- **`contract`**, in the layer and in what is signed.
- **A signature over another.** A value somebody signed is sent under the sender's signature too. The page refused it; now it reads the Data under both (`signature.under`) and writes it as it came. `ASignatureOverAnother_…`
- **A signature over two values is refused**, as in plang. `ASignatureOverTwoValues_IsRefused`
- **The signed bytes' escaping, a bug of ours from stage 1.** Only `+` was escaped, and plang's json writer also escapes `&`, `'`, `<`, `>` and everything outside ASCII. A contract says the whole address, so any address with an `&` was signed over other bytes than plang checks. `TheSignature_IsItsKeys_OverTheLayersSigningBytes` now has a contract with those characters.
- **plang accepts the browser's Ed25519 signature.** Those skipped tests run now. The P-384 two are still skipped.
- Already so, nothing changed: a number keeps its kind, a record says no name, `properties` is skipped. plang no longer sends `properties`, so that test writes them from its store.
- `browser/type/cdp/this.cs`: runtime2 lacks the fix, ours is kept.

## Limits, not fixed
- The page's reader goes 64 levels deep, signatures counted. plang allows 256 signatures on one value.
- A value plang encrypted is refused by the page (`UnknownSchema`). No stage asks for it yet.
- `document` has the trait of A1 for `<form name="body">` and `<img name="title">`, not for inputs.

## Smells checked
Glued name, creative name, second answer, fork, verb+noun, static without consent: none new. New names: `Element.around`, `isConnected`, `is`, `matches`, `attribute`, `Signature.under`, the error key `NotThisSite`.

## Gate
`./dev.sh full` on `95f4d2bc3` (planghost), once:

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 894 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang tests | 601 | 0 | 1 |

The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.
