# webserver stage 4, after security v4 (v13)

F19 alone. In `type/route/static/file`, beside `IsSent`: a file is sent only when the address spells each name as the disk does, in any case (`IsSpelled`). Else it is `Absent`.

- **What .NET reads as another name** (`video.`, `C:`, a short form) is seen by the path itself: it isn't the folder with the name in it.
- **What the disk takes for another name** is seen by the folder's list, which has the disk's own spelling.
- **The folder is listed only where the disk may have more names than one for a file:** it knows the name in the other case too, or the name has no letter. A disk like Linux's is asked one small question for each name, and no folder is read. The disk is asked, not the OS: a Windows disk mounted on Linux does the same.
- Only verbs a path has: `Combine`, `Exists`, `List`. Nothing on the locked core.

Test: a disk that opens a file by such spellings, over the test's own (`SpellingTests`), seen red first.
F20, F15 and the codeanalyzer's two small ones are left as ruled.
