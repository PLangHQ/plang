# Stage 2 of webserver, run 2: what comes in and what goes out

For everyone in the chain: coder, builder, codeanalyzer and security. Run 1 is through (73fd3294f): a server starts, answers a GET by running a goal, and stops. Nothing is merged after this run, and docs isn't in it.

**Read first:** `start.md` beside this file, whole. The coder's first step is to copy it over `test/plan/webserver/start.md`, which is older. The decisions are in `../summary.md`; "Stage 2, run 1 is through" there has a ruling for each point you raised. The rows below are the numbers in `brief-tests-2.md`. The rules are `CLAUDE.md` and `Documentation/v0.2/obp-patterns.md`.

After this run, a json API that needs no caller can be written in plang.

## Coder

**What comes in**

1. **`%!user.data%`:** the fields of a form (a file in it as its bytes), what the json is, plain bytes as binary, and the query when there is no body. The first who asks reads it. What was sent is data and nothing else: json that says `{"type": "path", …}` is a dict, never a path, and a field's name is a name, never a path into something.
2. **`%!user.path.query%`**, which run 1 left out. A name that wasn't sent is empty. **`%!user.cookie%`, `.header%` and `.ip%`** (`.ip4`, `.ip6`; `.proxy` is empty until stage 6).
3. **The size** (`request.size`, and a route's `max`): counted as it comes and as it unpacks, 413 as soon as it's over. First its default: `request.size` is empty today, not 16 kb (security, F13: `[Default]` isn't applied to a setting inside another). Find the cause, fix it there, and test that it reads 16 kb with nothing set.
4. **The time** (`request.timeout`, and a route's `timeout`): it holds the whole request, from the body to the work it started `in parallel`. 503, or cut when something has been written.
   - A visitor who leaves doesn't stop the goal: half an order is worse than an answer nobody reads. Its time does (100).
   - A page that starts a server is held to its time as any other, and the server ends with it (99). That is all it needs: a test, and nothing built for it.

**What goes out**

5. **`write out` says what it is:** a rendered page is html, a file has its own type, a number is text. Utf-8 is said where it's text.
6. **`response.set`** (status and headers), **`response.cookie`**, an action of its own (90), so `Cookie` and `Expires` leave `response.set` in the same commit, and **`response.redirect`**. After the first `write out` each is refused, and so is a line break in any of them. A cookie is `HttpOnly` and `SameSite=Lax`, and `Secure` over https, unless the step says otherwise.
7. **An error:** a step's own `throw` gives the visitor its message. Any other gives a number, the error's `id`, and the `error` channel has the whole error under it. The nice page is stage 5: plain text here.

**Events**

8. **`before request` and `after request`**, for all requests and for a pattern (`to /order/**`), as "The parts" in the plan has them. The pattern asks the one `path`, covers the folder it names, and ignores case (85).
   - The values in the path are set first and the event runs after, so what it writes wins (80). A route with `%user%` in its address never stands over the `%user%` that `LoadUser` sets.
   - An error in `before request` stops the page. One in `after request` leaves the answer as it was.

**From run 1**

9. `on start call X in parallel` is refused: the step promises that the goal is done before the port opens (98).
10. `type/webserver`: the flag `_isStopped` goes, if the server's own life can say it (told to stop before it runs, its life is over).
11. `type/list/this.cs:386`: the summary of `Property(…)` sits on a field. Move it.
12. `ANumberInThePath.test.goal` deletes `number-ran.txt` when it's done too. The builder builds it again.

**Leave as it is:** where a route's own parameters are read (`add route …, call Show id=%id%`). That question is with Ingi. `AListOfAddresses_TakesOneFromAVariable` stays red until stage 4.

**Rows that are green after it:** 1, 3, 18 (event), 19 to 24, 26, 29 to 40, 41 (`LoadUser`) and 42. A stub keeps its name and its comment, and you write its body so that it checks everything the comment says. None is removed, renamed or made weaker. If a comment is wrong, ask.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

- Build the 16 plang tests that have no `.pr`, and `ANumberInThePath` again.
- `set cookie …` is taught as `response.cookie` now, and `response.set` no longer mentions one. Measure three times each, live: set a cookie, with and without `expires`; a status; a header; a redirect; `before request, call …`; `before request to /order/**, call …`; `after request, call …`.
- A step that comes out wrong: read the whole prompt before you add a sentence.

## Codeanalyzer

The files the run touched, whole. In particular: who reads the body, and does only the first asker; does anything but the one `path` judge an address, now that the pattern does too; is an answer's head (status, headers, cookies) held in one place. The bench for a birth, a request and held memory: compare with your last row, not the parent's. What run 1 added is explained (97).

## Security

- What a visitor sends: can any of it become a live value, a variable's name, a header, a second answer, or a file's name on our disk?
- The size and the time: a zip bomb, a body one byte at a time, a form with a hundred thousand fields, json nested deep, work `in parallel` that outlives its time.
- A guard: an address that reaches a goal under `/order/**` without the event.
- What an error tells the visitor, and what a goal's own message can be made to say.
- Connections that aren't limited (F14) are for stage 6, before anything is on the internet (101).

## How much to test

Ingi has asked us to watch for over-testing. A full test run takes minutes, not an hour. A step that takes much longer should ask itself whether it needs to. Break code to see a test fail only where a silent failure would really hurt. When a step does run long, say why in your report. The gate is the coder's run on the last commit, and nobody runs it again on the same commit.

## Throwaway apps

In `/workspace/plang/scratch/`. Stand outside a folder when you delete it, and delete built apps there before a full test run.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer.

Ask, and don't build, when it would need a new member on the locked core, internal ones on `app` and its origins too, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
