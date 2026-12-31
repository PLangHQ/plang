# For the test designer: stage 8 of webserver, how far up a step ends

Small, and most of it is every event's, not the server's. Ingi's answers of 2026-12-31 (decisions 152 to 157, and 163, in `../summary.md`). Branch `webserver`, after stage 7, which is through. The rows go on from `brief-tests-7.md`.

**What it is.** `return`, `end goal`, `cancel it` and `redirect` are one thing with different levels:

| Step | What ends |
|---|---|
| `return`, `end goal` | the goal it's in |
| `return 2 levels up`, `end goal and 1 level up`, `end goal and previous` | that goal and the one that called it |
| `cancel it` | every goal up to the event, and what the event came before doesn't happen |
| `redirect to "/login"` | the whole request |

Today a `cancel it` with a step after it cancels nothing: the guard goes on, and the page runs.

## Write

**1. The plang tests,** each with its comment in `test/plan/webserver/start.goal`, under a new part `HowFarUp`:

- `module/on/cancel/EndsTheGuard`: `before request, call CheckAge`; `CheckAge` calls `Refuse`, which says `cancel it` and has a step after it. Neither goal goes on, and the page never runs.
- `module/on/cancel/BeforeAStep`: the same before a `file.read`, with `cancel it, value = "instead"`: the step's answer is "instead", and the goal that reads goes on.
- `module/goal/return/LevelsUp`: `end goal`, `end goal and previous`, `return %x%, 2 levels up`, each through three goals.
- `module/webserver/request/AGuardsStatus`: a `before request` goal that says `set response status 403` and writes "no ticket": the visitor gets 403 with "no ticket", and the page never runs.
- `module/route/static/WebFiles`: an `.mjs` and an `.ico` come with their own content type.

**2. The C# tests:**

| # | What | Must |
|---|---|---|
| **cancel it** | | |
| 147 | a step after it; in a goal three calls down; in a `foreach`; in an `if`; in an `on error` goal | nothing after it runs, in any goal up to the event, and what the event came before doesn't happen |
| 148 | before a request, a goal, a step, an action, a variable is set, a channel is written to | each is stopped, with the value `cancel it` gave as its answer. The goal around it goes on, as today |
| 149 | bound straight on the event, with no goal: `before X, cancel it` | the same |
| 150 | two events before one thing, and the first cancels | the second doesn't start |
| 151 | in an `after` event | the event's goals end there. What happened stays, and so does its result |
| 152 | an event inside an event: a guard's own `file.read` has a `before` that cancels | the read is cancelled, and the guard goes on |
| 153 | with no event running | an error that says there is nothing to cancel, 400 |
| 154 | a value that can't be read | that error, and nothing is cancelled, as today |
| **levels** | | |
| 155 | a `return` whose levels end inside the event's goals | the event says nothing, and what it came before happens |
| 156 | a `return` with levels to pass the event, before a goal; before a step | it cancels as `cancel it` does. The goal it came before counts as one level, and what is left goes on up |
| 157 | the same in an `after` event | goes on up, as today |
| 158 | a redirect inside an event that is inside a request | ends the whole request, as today |
| **a guard's status** | | |
| 159 | a `before request` that ends with 400, 403, 500; with 200, 302 by hand, 399 | the request ends there with that status; the page runs |
| 160 | it wrote something; it wrote nothing | the visitor gets that; gets the status and its words, as when the server refuses by itself |
| 161 | the same guard before a file | the file isn't sent |
| 162 | two guards, and the first says 403 and the second 200 | 403, and the second doesn't start |
| 163 | `after request` when a guard ended it, by a status and by `cancel it` | runs, and sees the status |
| **file types** | | |
| 164 | `.ico`, `.mjs`, `.wasm`, `.vtt`, `.webmanifest`, sent by a route | `image/x-icon`, `text/javascript`, `application/wasm`, `text/vtt`, `application/manifest+json`; the text ones with utf-8 |
| **slow uploads** (163) | | |
| 165 | bodies still arriving, on a route with a larger `max`, more than half of `request.concurrent` | the next waits `request.wait` and gets a 503; a page is answered meanwhile |
| 166 | such a body arrives whole, or its request ends | its place is free for the next |
| 167 | `request.concurrent` 1 | one upload still runs |

## Leave

The shared cache (it gets a run of its own), stages 3 and 5.

## Good to know

- Row 148: the kinds of a `before` are where `Handled` is asked in `PLang/app`. If one is missing from the row, add it.
- A test of today's behaviour that a row changes is changed with it: name it in your report, and don't remove it.
- Two rows that collide, or one that can't be tested as it's written: tell me, and go on with the others.

## When it's done

Commit, push, and send `ph-architect-webserver` the hash, how many rows have a test, which don't, and what I've missed.
