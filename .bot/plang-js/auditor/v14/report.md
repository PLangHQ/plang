# auditor v14: plang.js stage 3a (`1be4044c06..73579eea0b`)

**Verdict: FAIL. Next: coder**, for A1 (the architect may want to state the rule first).

## Previous reviews
| Bot | | Why |
|---|---|---|
| codeanalyzer v13 (PASS) | partial | v11/v12 closed the late `navigate` and late page content; the other lines of a late answer were not asked about |
| tester v14 (PASS) | partial | the seven guards hold; the late-answer tests (`ANavigate_ThatComesLate…`) send a `navigate` only |
| security v4/v5 (PASS) | agree on 4 to 6; partial | a binding from a page the person left is not among them |

## A1: a late answer writes and binds on the page the person moved to
**major**, cross-file. Missed by codeanalyzer, tester, security. Pre-merge.

`Page.land`, `Answer.move` and `Answer.step` ask `page.isPast` (`screen/element/page/this.ts:33`, `:48`;
`channel/answer/this.ts:56`, `:63`). `type/item/element/this.ts` (through `screen/element/selector/this.ts` `land`) and
`type/item/event/this.ts` `land` ask nothing. A selector is resolved against whatever page is there when the line arrives.

**Probed in Chromium** (temporary test on `Site`/`Page`, removed). `/product/a` is slow: its page, then
`element replace #price`, then `event` "click on #buy, call /cart/add id=A". The person clicks to `/product/b` meanwhile.
When the rest of A arrives:

```
shown:    /product/b | A costs 1 | Buy B
requests: /product/a; /product/b; /cart/add id=text|A      ← B's Buy button, clicked
```

A's page html is rightly dropped, and what steers it is applied to B. The binding stays as long as B's element does. In 3b
the values are the server's signed ones, so the wrong call is a valid one.

The `element` half has been there since 2a (then `call` of an element). The `event` half is new in 3a.

**Suggestion.** One question in one place: the answer says whether the person has left its page (`page.isPast(first)`), and
`element` and `event` don't land when it has. `Answer.arrived` is the one door all lines pass. A `plang-target` link or
form moves no page, so its writes still land. Test: the probe above, with both a write and a binding.

**For the architect:** should a `call` and an `error` of a left answer still happen? A `call` sends a request, and its own
answer is part of the left one. An `error` ("`#price` names no element") would show on the wrong page. My reading: drop the
`call`'s page effects but not the request, and keep real errors. That is a choice, not something the plan says.

## Deferred
| id | sev | What |
|---|---|---|
| A2 | minor, by reading | `body` and `html` outlive every page change (`Page.land` replaces body's children only), so an event a page binds on `body` runs on every later page, once more for each visit. Goes with security 5. missed_by: codeanalyzer, tester |
| A3 | minor, by reading | A page's `on.submit.before(() => false)` on a form that stays the browser's (a file input, `rel="external"`, another site) never runs, and nothing says so; the form is sent. The coder lists the file case; a guard that is silently skipped is worth a line in the plan |
| S4 | medium (security's) | A server's `before click` that calls a goal does not stop a submit button, and a page's own `() => false` bound after it does not run. Agreed. No server sends events until 3b: settle it before then |

## Checked, holds
- Depth limit: an event's answer starts at depth 0, but only a person's click or submit starts it, so no unattended loop through `call`.
- `navigate` and `call` to another site are refused before signing, from an event's action too.
- A nearer element's `before` runs first and `stop` reaches the browser at once when nothing is waited for.
- No C# production code, no locked surface.

## Tests
- `PLang.Tests.Js` on this container: 219, 217 passed, 2 skipped (P-384), 0 failed.
- Full gate: the coder's on `f654c2779d` (only docs and `.bot` since): one red, `ATeachingFileThatCantBeRead_…` (runs as root); plang 601, 0 failed.
