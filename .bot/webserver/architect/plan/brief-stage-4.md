# Stage 4 of webserver: files

For the coder, the builder, codeanalyzer and security. Stage 2 is through (c531c9d79). Stage 3 waits for the signature branch, so this one goes first (110). Nothing is merged into runtime2 after it, and docs isn't in it.

**Read first:** `start.md` beside this file, whole; the coder copies it over `test/plan/webserver/start.md` first. The decisions are in `../summary.md`, 106 to 114 are new, and its table "Stage 2 is through" has the rulings. The rows below are in `brief-tests-4.md`, and the test designer has written their tests.

## Coder

**First, each a commit of its own:**

1. **Merge runtime2 in** (c37cb067b: a `variable` that comes from outside is never read). Fifteen files have changed on both sides. Where the two disagree about what the code should do, ask.
2. **What stage 2 left:**
   - An event's pattern takes the words a route's address takes (107, row 72). The address's own reader knows what `%id%` is: nobody reads `%…%` a second time.
   - A template's values are escaped in xml as in html, whatever the xml is (108).
   - What a template rendered is text and goes out as its characters, an `.svg` too (109). Find why it is read as a file's name, and look at `file.save` and the console as well: is it the web's alone?
   - One internal member on the action answers whether it runs `in parallel`, for `webserver/start.cs` and `event/call/this.cs`.

**Then files:**

3. **`route.static`:** a route that answers for itself, beside `route/goal`. The list still only picks one (111, rows 49 to 52). An address may have `*` and `**`. How exact each is, its segments say, as today: a word, a typed value, a value, a name with a `*` in it, `*`, `**`.
4. **The file is asked for as a path in plang,** by the server's app, from the request's one settled path, so the gate judges it. What is never sent is judged on the file it lands on, not on the words asked for (112, rows 53 to 57). A visitor learns nothing from a 404. When the gate refused, the `error` channel says why.
5. **What sends a file** is one place, for a static route and for `write out file` (113): its type, its tag and its time, 304, a part, packed or not, and the bytes as they stream (rows 58 to 68, 74, 75). `path.file` has `Stat` and `Open` already; `type/answer` stays the one place a head and bytes go through.
6. **An event on a file's address** makes the app, and only that does (rows 69 to 73). The guard runs for a 304 and for a part too. The time holds the events, not the sending.

**The tests** (7d84a85d6) are in `StaticRouteTests`, `NeverSentTests`, `FileSentTests` and `FileEventTests`: stubs, so you write each body to check everything its comment says. None is removed, renamed or made weaker; if a comment is wrong, ask. The test designer's three questions, ruled:

- **The case of a file's name:** the disk decides. On Linux `/img/logo.png` isn't `Logo.PNG`, and it's a 404. What guards and what is never sent ignores the case everywhere, so a case-blind disk opens nothing.
- **A name stored on the disk as `e` and an accent:** nothing is built for it. It is found when the disk finds it.
- **A named pipe or a device in a served folder:** only an ordinary file is sent. If `Stat` can't tell them apart without a new member, leave it and say so.

`AListOfAddresses_TakesOneFromAVariable` is green after this.

If it needs a member on the locked core, internal ones on `app`, `path` and `file` too, stop and ask.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

- Build the seven new plang tests. `cache 1 year` is 365 days (`max-age=31536000`), since a duration has no year.
- `write out file "film.mp4"`, `add static route` with several addresses, and `cache 1 year`: three times each, live. The rest was measured in stage 1.
- A step that comes out wrong: read the whole prompt before you add a sentence.

**Your question on b15b57d091 is answered:**

- **`cache 1 year`:** your (a). The test says `cache 365 days`, and `max-age=31536000` stays. That a duration knows no year goes to the backlog, since it's the core's.
- **`NeverAGoal`:** your (b). The save step and the `.data` case go out of the plang test. A folder that git ignores isn't put in it by force, and the rule is one: a name that begins with a dot. `.env` and `.hidden/` show it there, and `/.data/note.txt` is in `NeverSentTests`. The comment in the test and in `start.goal` says `a goal, a .pr and what begins with a dot are never served`.
- Then the plan's tests once more, all of them, with their count.

## Codeanalyzer

The coder's own choices (`coder/v11/result.md`, "Small things I settled") are right as they are, so they aren't raised again unless the code does something else. Two things to look at with fresh eyes:

- `type/file` tells a static route's file from one a goal writes out by whether `_cache` is null, in six places. Is that two kinds of one thing?
- `request.Send(…, isTimed)` and `request._time`: does the time have an owner that could stand still by itself?

The files the stage touched, whole. In particular: does one place send a file; does each route answer for itself, or does the list or the server ask what kind it is; is a file's name judged in one place. The bench for a birth and a request, against your last row (`webserver r4` and after), and held memory once with its rests: files are what a server holds most of.

## Security

- Can a file be fetched that no route covers, or that 112 names? Other spellings, links, a case-blind disk, a name that changes between the asking and the opening.
- Can a guarded film be fetched past its guard: by a part, a 304, a HEAD, another spelling, a cache between, a packed copy?
- What a visitor can make the server hold: many slow readers, many parts, files packed again and again.
- F16, F17 and F18: closed?

F14 (connections) is for stage 6. F15 (`cancel it` with a step after it) waits for Ingi.

## How much

A stage of about three hours for the whole chain. Break code to see a test fail only where a silent failure would really hurt: here, rows 53 to 57 and 69 to 72. If a round starts to find only small things, say so in the verdict and pass it with a list: what is small goes with the next stage's coder.

## Questions

`verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer. Anything smaller you settle, and say so in your summary.
