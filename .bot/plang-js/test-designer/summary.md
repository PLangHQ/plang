# test-designer, plang-js

**Version:** v3

**What this is:** the tests of plang.js stage 3a: what the server sends to steer a page (`element`, `call`, `event`,
`navigate`), and a page's own code before and after what plang.js does. (v1 stage 1, v2 stage 2a.)

**What was done:** 31 new cases in `PLang.Tests/Wire/js/plang/` (`ElementTests`, `EventTests`, `NavigateTests`,
`BeforeAfterTests`, one in `GoalTests`, one in `ShowTests`); 2a's asks of an element moved from `call` to `element`.
191 plang.js tests: 47 red (29 new, 18 moved ones that fail on "there is no type 'element'"), 142 pass, 2 skipped
(P-384). Two new cases pass already: a submit's and a goal call's before stop on `false` alone. Red they take 2m28s,
all green (against a throwaway patch) 1m17s (machine pl-plang-js). plang tests wait for 3b.

**What the tests pin beyond the plan** (change the test if the architect says otherwise):
- `app.screen.element[selector].on.click`, on any element; `app.type.error.on.show.before/after`, the before handed
  the error (`error.message`);
- an event record's `when` is `before`;
- `show` makes seen an element hidden by `hidden` or by its own `display:none` (a stylesheet's hiding isn't pinned);
- `focus` and `scroll` of many: one of them;
- the goal depth limit is between 2 and 100 requests;
- an error for an event on nothing names the selector;
- `navigate` with no address is written with `"value": null`.

**Watch for:** `Type.read` turns a null value into `Null` before the type sees it, so a `navigate` with only a `step`
needs the type to take that. A build doesn't overwrite a hand-changed file under `bin/.../js`.

**Code example:**

```csharp
site.Answer("/bind", await site.Event("#buy", "click", await site.Element("append", "#log", await site.Text("a")),
    await site.Goal("/cart/add", "id", await site.Text("five"))));
```

**Next:** the coder builds 3a to make them pass.
