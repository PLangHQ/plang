# What the codeanalyzer said of v13 (its v12): FAIL

1. **Another case is a 404 on a case-blind disk under Linux** (a Windows folder in a container, SMB, vfat). The name is the listing's pattern, and .NET matches a pattern as written on Linux. The test's made-up disk matched in any case, and hid it.
2. **A visitor makes the server list a folder for an address that is nothing.** `GET /é` listed 20,000 files: 59 ms, 25 MB.
3. Small: a folder that can't be listed is a plain 404, with nothing on the `error` channel.

`answer.Cut` on an ended answer and the two `Send`s on `request` are still the next stage's.
