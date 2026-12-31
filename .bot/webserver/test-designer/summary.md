# test-designer: webserver

**Version:** v5, the tests for stage 8 (how far up a step ends) and stage 5 (pages). v1 was stage 2, v2 stage 4, v3 stage 6, v4 stage 7.

## What this is
Stage 8: `return`, `end goal`, `cancel it` and `redirect` as one mechanism, a guard's status, five file types, slow uploads. Stage 5: the layout, `before page load`, error pages for a browser.

## What was done
- Stage 8 (e9d469f92f): five plang tests under `HowFarUp`, rows 147 to 167 as stubs; after the architect's rulings, a few more cases.
- Stage 5: plang tests under `Pages` (eleven), rows 168 to 188 as stubs (`test-plan.md` lists them), `LayoutTests.cs` and `ErrorPageTests.cs`.
- Changed: `ForeachChainTests` expects `cancel it` with no event to be an error.
- The classes touched were built and run: every stub fails. No full sweep; the plang tests aren't built or run.

## To know
- The brief asked for stage 5's plang tests under `test/module/webserver/`; they are under `test/plan/webserver/`, as CLAUDE.md says for a plan's tests.
- `TheAppsOwnPage` uses status 418 and `test/system/error/418.html`: all tests share `test/` as their app, so an own 404.html or 500.html would change other tests' pages. 404 and 500 are row 179.
- `set layout` and `before page load` aren't taught yet; the builder will need them.

## Code example
```plang
- get http://127.0.0.1:%server.port%/page, headers Accept: "text/html", write to %page%
- assert %page% contains "the menu"
```

## Next
Coder and builder for stage 5 after stage 8.
