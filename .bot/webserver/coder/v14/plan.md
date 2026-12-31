# webserver stage 4, after the codeanalyzer's v12 (v14)

Tests first, seen red, on a made-up disk that lists as .NET does here.

1. **The spelling is asked last,** of a file that is there: `type/file` asks its kind for a refusal once the disk has said it is a file. What isn't there is a 404 with no folder read.
2. **One listing for each name,** not two: the last name is a file, each before it a folder.
3. **The pattern** has `?` for each plain letter, and `*` for what isn't ASCII. It is only wider than the name; the exact compare after it decides.
4. **A folder that can't be read** answers why, so the `error` channel has it.

Nothing on the locked core.
