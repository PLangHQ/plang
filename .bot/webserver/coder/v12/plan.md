# webserver stage 4, round 2 (v12)

Tests first, seen red: `/a:b.goal` and `/x:y.pr`; a guard's parallel work is cut after a send that throws; it gets what was left of the time, not the whole of it.

1. **Every part of a name between `:` is judged,** each trimmed.
2. **`type/request/time`**: made with its length, runs from birth. `Stand()` is a hold that keeps what is left and lets it go on when disposed. The time of what runs after a request is one too.
3. **`type/file` is what both share,** and what a goal writes out. `type/route/static/file` is the static route's kind: which of the app's files it may be, what a browser is told of keeping it, a 304, `If-Range`, that it is all of the answer, and that the time stands for it.
4. **`file.Found()`** asks the gate and the disk once, whoever asks first. `request.Send(file, context)` asks it before the answer is held, so both callers hand over a file and nothing else.
5. **`type/header/list`**: the headers of a message and of an answer, asked by name.

Patterns: a type per kind, decided at birth; one door; the first asker loads it; one question, one answer, on the element.
Nothing on the locked core. Then `./dev.sh full` on the last code commit.
