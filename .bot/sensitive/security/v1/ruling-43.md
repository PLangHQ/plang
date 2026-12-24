# security: ruling 43 (read at 7af24176d, by reading only, nothing run)

Three holes: one for each place.

## 1. A window's page (High once 43 is built)

`window.post` and `window.call` send to whatever the window shows now (`window/type/window/this.cs`, `Post`, `Call`).
Only the inbound direction checks that the page is plang's own (`page.cs`, `Called` → `Ours`). A window that followed a
link, took a title bar `navigate`, or was sent to a website gets the real characters: the site's `message` listener, or
a function it names like the goal. A window is also paired with a page by title and order (`window/list/this.cs`,
`Free`, `_opening.TryDequeue`), so `%window%` need not be the page the step opened.

Close: a send that holds a secret goes only to a page of plang's own, else the step stops. Check inside the same
evaluation, not before it (the page can move between the two): the first statement is
`if(location.href!=='<the address C# checked with IsPlang>')throw …`. `location.href` and `!==` can't be overridden by
the page. A send with no secret is unchanged.

Left: "plang's own" is any file under the app folder, so a saved web page shown from there counts. Same trust as
`plang()` has today.

Also (decision 21): `PageGoalFailed` carries the page's own exception text. A page that throws with the password in its
message puts it into plang's error. When the arguments held a secret, the error leaves the page's text out.

## 2. `archive.pack`

The packed Data keeps its type inside, but `%packed%` is an `archive`, not a secret, and an archive writes
`{value: <bytes>, held}` in every view (`archive/this.cs`, `[Out, Store] Value`). With the real characters packed,
`write out %packed%`, a prompt with `%packed%` (against 41), a request or `base64` of it gives gzip or deflate bytes
anyone can open. 16 (built from a secret is a secret) is lost here.

Close: an archive packed from a secret shows `****` where it is shown (it is itself secret), and gives its bytes where
a named use takes them (file, request, unpack). That is a member on the archive type. Smaller: `pack` of a secret
needs `To`, and stops without it.

## 3. A sub app to its parent

The link is plain json (`parent/this.cs`, `Run` → `Json`, `application/json`), and the parent reads it as ordinary
values (`context.Json.Parse`, or the host goal reading the message). The secret arrives as a text: the parent's
`write out`, errors, traces and llm messages show it in clear. `pack` keeps the type, this does not.

Close: the value crosses with its type and the receiving side makes a `sensitive` of it. If the receiver can't yet, a
secret across the link stops. The same code carries the parent's call to a sub app (`%container.goal[…]%`, read at
`display/this.cs` `Called`) and both replies, so the ruling should name all four directions.
