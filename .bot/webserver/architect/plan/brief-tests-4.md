# For the test designer: stage 4 of webserver, files

Stage 2 is through (c531c9d79): a server answers with a goal. `add static route` is taught and builds, and its action answers `NotBuiltYet`, so each test here is red before the code. Branch `webserver`. Stage 3 comes later, so nobody signs anything here.

**Read first:** `start.md` beside this file: "Files" under "What the developer sees", "One request, from start to end" and "What must hold". The decisions: 8, 9, 12, 38, 58, 59 and 107 to 114 in `../summary.md`. The rows go on from `brief-tests-2.md`, and so do the ways of testing (`PLang.Tests/Modules/App/Modules/webserver/ServerFixture.cs`).

## Write

**1. The plang tests:** the six rows under `Files` in `test/plan/webserver/start.goal`, each at the path the index says, in words as a developer writes them, and one more, with its comment in the index:

- `module/output/write/APart`: a goal says `write out file "film.mp4"`; asked for a part, the visitor gets that part.

In `route/static/Cache`, one file has a route and a time of its own (`"/css/**"`, and `"/css/font.css", cache 1 year`). In `StarAndTwoStars` there is also a pattern in a name, `/img/icon-*.png`. In `NeverAGoal`, a file called `.env` too. The `.pr` files are the builder's.

A film in a test is a small file of made-up bytes with the right name.

**2. The C# tests:** the table. Where a row holds several cases, they are one test with arguments.

| # | What | Must |
|---|---|---|
| **Which route** | | |
| 49 | `/img/**`, `/img/*`, `/img/icon-*.png`, `/img/logo.png`, and `/**` beside a goal's `/product/%id%`, added in different orders | the most exact one answers, whatever the order |
| 50 | the most exact route has no such file, a wider one has | 404 |
| 51 | a POST to a static address; a HEAD | 405 that says GET and HEAD; the headers alone, with the file's length |
| 52 | the same static address added again with another `cache`; removed | the later one holds; 404 |
| **Never sent**, under `/**` | | |
| 53 | `/Start.goal`, `/START.GOAL`, a `.pr`, `/.build/…`, `/.data/…`, `/.env`, `/img/.hidden/a.png` | 404 |
| 54 | `/.well-known/a.txt` under `/**`; under its own `/.well-known/*`; `/.well-known/.secret` and a goal in there, under its own | 404; sent; 404 |
| 55 | other ways to write a goal's address: `/img/../Start.goal`, `/img/%2e%2e/Start.goal`, `/Start.goal/`, `/Start.goal%20`, `/Start.goal.`, `/Start.goal::$DATA`, `/Start%2Egoal` | never the goal |
| 56 | a link in the folder: to a file in the app, to a goal in the app, to a file outside the app | sent; 404; 404 with nobody asked, and nothing of our disk in the answer |
| 57 | a folder; a file that isn't there | 404 |
| **What is sent** | | |
| 58 | html, css, js, json, svg, png, mp4, pdf, a name with no known ending | its own type, utf-8 said where it's text; `application/octet-stream` |
| 59 | an empty file; a name with a space, `é`, `#` or `%` in it | sent |
| 60 | `If-None-Match` with the tag it was given, with several, with `*`, with another; `If-Modified-Since`; both, which disagree | 304 with no body; the last two: the tag decides |
| 61 | the file changed since, also when its size is the same | sent anew, with a new tag |
| 62 | no `cache`; `cache 30 days`; each with an event on the file's address | the browser asks each time; `max-age=2592000`; `private` in both |
| 63 | parts: `bytes=0-99`, `100-`, `-100`, an end after the file's end, a start after it, several parts, one that doesn't read; `If-Range` that fits and one that doesn't | 206 with that part, for the first four; 416 with the length; the whole file for the rest, but for the `If-Range` that fits |
| 64 | a text file, with gzip or br taken, with neither, with `q=0`; a picture; a part of a text file | packed; as it is, for the rest. `Vary` is said wherever packing could have changed the answer, and the packed file has another tag |
| 65 | a big file (200 MB, made in the test and deleted) sent whole | never held in memory. The bound sits between the two states: a few MB against 200 |
| 66 | a file that takes longer to fetch than `request.timeout` | sent whole |
| 67 | a visitor who leaves in the middle | the file is let go: it can be deleted, and the server goes on |
| 68 | what is held after 3,000 files, against after 300 | doesn't grow |
| **Events on a file** | | |
| 69 | 100 files with no event on their address; `before request, call LoadUser` with no address; an event on another address | no app is made, and `LoadUser` doesn't run |
| 70 | `before request to /video/**`, whose goal does nothing, redirects, throws with 403, cancels as its last step | sent; 302; 403; not sent |
| 71 | the same guard, for a 304, for a part, for a HEAD, and for row 1's ways to write the address | it runs each time |
| 72 | `before request to /product/%id%`, `/product/%id%(number)`; `{id}`, `%` alone, `?` in a pattern | runs for `/product/5`, and for `/product/abc` too; refused, naming what is wrong |
| 73 | `set response header` in the guard; `after request to /video/**` | on the file's answer; runs when the file has been sent, with its status and duration |
| **A file a goal writes out** | | |
| 74 | big, as in 65; asked for a part; after something else has been written; with `set response status 201` before it | not held; the part; the whole file; the whole file with 201 |
| 75 | a goal, a `.env` | sent: here the goal chose it. A file outside the app is refused, as row 35 |

## Leave

What packing a goal's page would do (114), signatures, the layout, https, the numbers. Security's F15 (`cancel it` with a step after it) waits for Ingi: here a cancel is always the last step. F17 and F18 (templates) are the coder's own small tests.

## Good to know

- Rows 55, 60, 63 and 64 need a request no .NET client changes on the way: write it to a socket where that matters.
- Row 72 is a pattern's own row and isn't about files. It is here because the guard on a film is written the same way.
- A test that waits, waits on something that happens. Row 66 sets the time small and reads slowly.
- A row that can't be tested as it's written, or two that collide: tell me, and go on with the others.
- Look for what I've missed. A visitor writes the address and the headers, and the server opens a file by them.

## When it's done

Commit, push, and send `ph-architect-webserver` the hash, how many rows have a test, and which don't. About an hour. If it looks like much more, tell me what takes the time.
