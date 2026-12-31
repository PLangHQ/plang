# coder v4: plang.js stage 2a

Commit `711bf55d4`. A page with `<script type="module" src="/js/plang/app/start.js">` sends its links and forms as signed Data and shows what comes back.

## Built
As `plan.md` here lists it, plus:
- **The goal-call form of `call`**: `"value":{goal}`, each property an input. A test of its own.
- **A redirect to another site is refused** (`mode: 'same-origin'`). Not in the plan. `fetch` follows a redirect, so an open redirect on the site would have run another site's html as this one's own, beside the user's key. The test was red without it: that html took the page.

## Not built
- **`on.click`**: it doesn't fall out. A browser default must be stopped at once, while a `before` is awaited, and it would need listening on any element.

## Tests
- The 28 were green at the first run. None of their steps changed.
- Mine: a form's inputs each as its type; a `before` that throws; an answer's lines together; a page asked for earlier; a step to a section; a goal call; a failed answer with nothing in it; a redirect to another site (GET and POST).
- `Page.cs` and `Site.cs` got a second origin (`localhost`), a redirect and a goal call.

## Names that differ
- `code` is at `app/type/code`, as in C#, not `app/type/item/code` (the stage file).
- `Site.cs`'s names needed no change.

## What in the plan didn't hold
- `app.screen.element["#order"].data.qty > 0` (`plan.md:38`): a Data's value is async, so it can't be compared like that. A selector has `on`, not `data` or `submit()`; a `Form` has them.
- `on.show.before(… return true)` "in place of plang's" (`plan.md:39`): here a `before` that answers **false** cancels, as the tests have it. Stage 3 needs one rule.

## My choices, where the plan is silent
- An answer's first line without an element replaces what is in its place; the later ones go behind it.
- An answer whose page was left, or that a later page overtook, isn't shown.
- A form with a file input or `method=dialog` stays the browser's.
- Number inputs are numbers (empty: null). A checkbox without `value` is a bool, with one its text when checked. One name on several is a list. Dates are text.
- An answer that isn't plang's format is `NotPlang`, and its fix suggests `rel="external"`.

## For later
- After a redirect inside the site, the address bar shows the address asked for, not the one that answered (2b).
- A signed property loses its signature when it is written again (stage 3, decision 30).
- An address with a `*` in its path is read as a pattern, so a link to one can't be called.

## Gate
`./dev.sh full` on `711bf55d4` (planghost), total / failed / skipped:

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7232 | 1 | 6 |
| Types | 1311 | 0 | 4 |
| Wire | 840 | 0 | 9 |
| Data | 978 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1679 | 0 | 6 |
| plang tests | 567 | 0 | 1 |

The red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too (`v1/baseline-tests.md`). The gate exits 1 for it.
