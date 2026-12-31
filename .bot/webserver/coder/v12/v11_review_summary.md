# What the codeanalyzer said of v11 (its v10, on 07f65271f): NEEDS WORK

1. **A goal or a `.pr` with a `:` in its name is served.** The name is cut at the first `:`, for Windows' `Start.goal::$DATA`, and the rest is never judged.
2. **The request's time isn't given back as it was.** A send that throws leaves no time at all, one that succeeds starts the time over, and no test holds the giving back. The time is a thing of its own: `request/time`, with a hold that is let go however the send ends.
3. **`type/file` is two kinds told apart by `_cache == null`,** and `isTimed` is the same bit again. The static route's file is a kind of its own.
4. **A file is made ready to send in two places,** which differ in what they stat.

Smaller: a header is looked up by name in three places; the names `says`, `said` and `found`; `IsSent` measures path lengths.
Not mine: the broken seal in the channel, the xml question answered twice, a guard that only sets 403.
