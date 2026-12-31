# test-designer, plang-js

**Version:** v2

**What this is:** the tests of plang.js stage 2a: a plain HTML page with plang.js on it sends its links and forms as
signed Data and shows what comes back, against a stand-in server in the test.

**What was done:** 28 cases in `PLang.Tests/Wire/js/plang/` (`SendTests`, `ShowTests`, `GoalTests`, `FailureTests`),
with `Site.cs` (the stand-in) and a larger `Page.cs`. All 28 are red: there is no `js/plang/app/start.js`. Stage 1's
tests: 72 pass, 4 skipped. All 104 run in 24 s (machine pl-plang-js). plang tests wait for 2b.

**Names the coder follows** (the doc comment of `Site.cs`): the page's one script is `/js/plang/app/start.js`, which
sets `window.app`; `app.goal[address].call(data)` is awaited to the answer's end; `app.goal[address].on.call.before/after`;
`app.screen.element[selector].on.submit.before(run)`; `plang-target`; class `plang-error`.

**What the tests pin beyond the plan** (change the test if the architect says otherwise):
- the contract is `plang request <METHOD> <absolute url>`, in one place: `Request.Expected` in `Site.cs`;
- the size cap is below 32 MB;
- an error is also written with `console.error`;
- plang.js takes a link or form by preventing the event's default before a listener on `window` added later runs;
- a call's record: `{"type":{"name":"call"},"value":{element, verb},"property":{"value": data}}`.

**Not covered:** `on.click`; a goal call sent by the server (stage 3); "a Data changed after one send" as such, since
the browser's Data has no way to be changed (the test pins a signature per send, and the caller's Data left alone).

**Code example:**

```csharp
await using var site = new Site().Page("/", """<a id="go" href="/add">go</a><ul id="list"></ul>""");
site.Answer("/add", await site.Call("append", "#list", await site.Html("<li>new</li>")));
await using var page = await Page.Open(site);
await page.Click("#go");
```

**Next:** the coder builds 2a to make them pass.
