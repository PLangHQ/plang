# codeanalyzer v3: plang.js stage 2a, FAIL, next: coder

Judged `d067359e8`. Scope: the stage's diff, touched `js/plang` files read whole.

Patterns: a type per kind (2) holds (`call`, `code`, element kinds); the value answers (8) holds (`land`, `show`);
first asker loads (11) holds. The findings that fail it are behaviour.

## Behaviour (each seen in Chromium with a throwaway probe, unless it says otherwise)

1. **`<a href="#">` replaces the page.** `screen/element/link/this.ts:21`: `url.hash` is `''` for an empty
   fragment, so `#isSection` is false. Clicking it sent `GET /` and the answer replaced the body. This is the common
   "button" link, and the brief leaves `#…` to the browser.
   Fix: ask whether the address says `#` (`node.href.includes('#') && goal.isCurrent`). `/other#` stays plang's.

2. **One mistyped selector binding breaks every form.** `screen/element/selector/this.ts:25`: `has` calls
   `matches` unguarded. After `app.screen.element['#a['].on.submit.before(…)` (accepted), another form `#b` sent
   nothing and showed `SyntaxError … '#a[' is not a valid selector`. `EventList.of` asks every event's item.
   Fix: the selector refuses itself when it is made (`SelectorInvalid`), so the binding line fails, and `write`
   still refuses. `on/this.ts:34` also calls `of` outside the try, so the second throw escapes raw.

3. **Scripts don't run in order.** `screen/writer.ts:17-25`: `<script src=…></script><script>use it</script>` in an
   answer runs the inline one first (`typeof window.lib` was `undefined`). The doc comment says "in their order", and
   decision 33 says "as on a direct load". `async=false` orders external scripts only among themselves.
   Fix: put each non-async external script in and await its load before the next. No test has two scripts.

4. **A goal call in an answer wipes the error before it.** Answer `[error "card declined", call goal /cart]`: zero
   `.plang-error` on the page afterwards. `goal-call` → `Message.start` → `asker.clear()` (`message/this.ts:46`).
   Clearing belongs to the person's next ask, not to a call the server makes inside its own answer.
   From reading: the nested message also starts at `replace`, so it takes the place of the outer answer's earlier
   lines in the same target.

5. **A file input tied by `form=` is sent as `""`.** `screen/element/form/this.ts:30`: `querySelector` sees only
   descendants, while `#inputs` reads `form.elements`. The form was taken and signed `doc: text ""`, so the file is
   lost with nothing said. Fix: ask `form.elements`, the same list that is sent.

6. **A link whose path has a `*` is taken, then refused.** `/files/a*b` sent nothing and showed
   "is a pattern of goals". The coder listed it "for later"; the branch makes it, and the browser would
   have followed it. Fix: an address a link, form or popstate asks for is a `Goal`; only a developer's
   `app.goal[…]` names a pattern. Patterns bound on events still run for it.

7. **An input named `__proto__` is dropped.** `form/this.ts:41-47`: assigning that key on `{}` is no property. The body
   held `n` only. Fix: collect pairs and `Object.fromEntries`.

## Deletion test

Eight guards removed at once; SendTests, ShowTests, GoalTests and FailureTests all stayed green:
`message.isLeft` (page), the hash scroll, `scrollTo(0, 0)`, `url.hash = ''`, `cache: 'no-store'`,
`!node.isConnected` in `Element.fail`, all of `Form.takes` (other site, `dialog`, file input), and the submitter's
`formaction`/`formmethod`. `Form.takes`, `isLeft` and `isConnected` need a test: each fails silently. The others are
the coder's call.

## Simplification and OBP (same round; all small)

8. **`Html` is a kind of `code` that isn't a `Code`.** `type/code/kind/html/this.ts` copies `#source`, `letters` and
   `output`. It should extend `Code` and override `show` only.
9. **Stored twice.** `ElementCall` and `GoalCall` hold `#element`/`#verb`/`#goal` beside `#value`, which holds them.
   `Form` holds `#form`, the node `Element` already holds.
10. **An unreadable `goal`/`element`/`verb` becomes the word `null`.** `call/goal/this.ts:25`,
    `call/element/this.ts:25-26`: `Data.value()` answers Null on failure, so this would call `/null`. From reading.
    Read it once, in one place, and refuse with the Data's own error.
11. **`Form.has` is never asked.** Only a bound-on item's `has` is, and no user code can reach a `Form`. It exists
    to satisfy `Bindable`; either the selector hands out the moment, or say so.
12. **`Signature.read(reader, null, name)`** (`data/schema/signature.ts:10`): a null placeholder to get at the name.
    Take the name where the data layer is read, or give it its own parameter without the dead `_type`.
13. **Names.** `placeFailure` is verb+noun. `failure` (`element/this.ts:57`, `page`) is whatever element stands next,
    an error or not. `there` in the append writer is the `element` it replaces. `on/this.ts:30-33` assigns inside an
    expression, twice.

## Shape smells, the rest of the list

No: naked collection, middleman, cross-file lock, split lifecycle, broken seal, clr leak, late stamp (new),
envelope (`Site.cs` builds the `call` record by hand, test only, and says so), eager placement, `Async` names,
history comments. Second answer: a form says what it holds twice (`data` for a POST, `#query` through `FormData`
for a GET); they differ on purpose (browser's query), so no change asked. `Site.Call` and `Site.Goal` are near copies
(test).

## Open for the architect (not counted in the verdict)

- **Parts can land out of order.** Only the page guards against an overtaken answer; `Selector.land` doesn't look at
  `message.started`. Two quick clicks into one `plang-target` can leave the older answer. From reading.
- A page answer's `<body>` attributes (a class) are dropped by the template parse; only title and body content land.
- What a `before` answering false means (the plan says one thing, the tests another), and `on.click`: the coder's two.

## Bench

See `bench.md`.
