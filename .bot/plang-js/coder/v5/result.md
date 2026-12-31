# coder v5: codeanalyzer's round on stage 2a

Commit `b6a1241c5`. All thirteen findings done.

| # | What changed |
|---|---|
| 1 | A link whose address has a `#` and is this page's stays the browser's, `#` alone too |
| 2 | `Selector` refuses itself in its constructor (`SelectorInvalid`), so the binding line fails and no form does. `On.start` runs each step through one place that takes its failure |
| 3 | `ScreenWriter.run` makes the scripts run after the part is on the page: each when the one before it has run, then modules and `defer`. One the browser never runs (json, `nomodule`) holds nothing back |
| 4 | A call in an answer belongs to that answer (`Message.first`): it clears nothing and its lines follow the ones before. An error said before a page is put on that page too, where it was lost with its asker |
| 5 | The file check asks `form.elements` |
| 6 | Links, forms, back/forward and a server's call make a `Goal`; only `app.goal[…]` names a pattern |
| 7 | `Object.fromEntries` |
| 8 | `Html extends Code`, overriding `show` alone. The type list picks it by kind, so `Code` doesn't know it |
| 9, 10 | `Call` is the base of both calls: it holds the value once and reads a word of it in one place, refusing one that is missing or unreadable. `CallReader` picks the kind |
| 11 | `Form.has` stays, and its comment says why |
| 12 | `Signature.layer(reader, name)`; no null placeholder |
| 13 | `placeFailure`/`failure` are gone: an element says the verb an error stands `beside` it by, and its `neighbor` there |

Also: a link to a section like `#100%` threw after the page was shown. The browser goes to the section itself now.

## Tests
- Red on `d067359e8`'s scripts, green now: findings 1 to 7, 10, the call's place, the section.
- Guards, each removed in a throwaway copy and each red: `isLeft`, `isConnected`, `Form.takes` (other site, `dialog`, file input) and the button's `formaction`.
- Still without a test: `cache: 'no-store'` and `scrollTo(0, 0)`.

## Left for the architect
The analyzer's open points: parts that land out of order in one `plang-target`, a page's `<body>` attributes, what a `before` answers, `on.click`.

## Gate
`./dev.sh full` on `b6a1241c5` (planghost):

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7232 | 1 | 6 |
| Types | 1311 | 0 | 4 |
| Wire | 850 | 0 | 9 |
| Data | 978 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1679 | 0 | 6 |
| plang tests | 567 | 0 | 1 |

The red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
