# webserver, builder v5: stage 4, files

## Built
Six of the seven new tests, copied unedited from a throwaway app at the same paths: `on/event/BeforeAFile`,
`output/write/APart`, `route/static/{APart, NeverAGoal, OnlyWhatHasARoute, StarAndTwoStars}`. The steps the
handoff names are right: the pattern is kept, `write out file` is `file.read` and `output.write`, `Range` is a
header text, `*` and `**` reach `Path` as written.

`route/static/Cache` is not committed: one step can't be built.

## Measured, live, three times each

| Step | Result |
|---|---|
| `write out file "film.mp4"` | 3 of 3 |
| `add static route "/favicon.ico", "/css/**", "/img/*"` | 3 of 3 |
| `add static route "/logo/*", "/brand/**", cache 30 days, to %server%` | 3 of 3 |
| `add static route "/font/**", cache 1 year` | **0 of 3** |

## `cache 1 year`
The writer answers `1y` or `1 year` (a duration parses neither), then `365d`. The step check then refuses it:
`1 is in the step but not in your answer`. A duration holds a number only when the whole span is that number in
one of its units (`type/item/duration/this.cs:114`): 365 days is never 1. No teaching can make it build.
`cache 365 days` in the same test builds `Cache="365d"` and the test passes (tried in the throwaway app only).

## Taught
The writer's prompt had `on.cache` listed for that step (0.91), against the option's own note ("never an
on.cache clause"), and the writer added one. `builder/llm/decider.json`, `on.cache`: a route's browser time is
not it. `pick_golden.json` re-pinned; the diff is that sentence.

## The plan's tests: 39, 37 pass, 1 red, 1 stale
- `Cache`: stale, above.
- `NeverAGoal`: red. `save "kept" to 'site/.data/kept.txt'` → `Permission denied: … it is in an app's stores,
  which no permission gives`. With the file put there and the step taken out it passes (tried in the throwaway
  app only).

Both are asked in `verdict.json`.

`PickListTests` 8 of 8. No module or type teaching changed, so the page goldens weren't run. No `./dev.sh full`:
this adds `.pr` files and one decider sentence, and the coder's gate on `a9db37463` stands for the C#.
