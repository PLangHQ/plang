# Keys the bots have shown

Every time a bot printed a key or left one where others could read it, and whether plang would have stopped it had the work been a plang goal and not bash, python or C#. Asked for by Ingi, 2026-12-25. The architect keeps it; a bot that shows a key tells the architect the same day. No key is ever written here, not a part of one either.

The rows are in the order they were reported.

"On `sensitive`" means plang with that branch merged. (run) = a test or a run showed it; (by reading) = only the code says so.

| # | When | Key | What happened | Where it is now | Replaced? | Would plang have stopped it? |
|---|------|-----|---------------|-----------------|-----------|------------------------------|
| 1 | 2026-10-25 | OpenAI, the last 4 characters | The architect checked in bash which key the container had, and printed its end | The architect's session log | No | **Yes, on `sensitive`** (by reading). A goal can ask whether the key is empty or equal to another, and nothing else about it. Shown, it is `****` |
| 2 | 2026-10-25 | GitHub | It stood in the git remote address in doc2's container, so `git remote -v` would show it. doc2 found it and said it hadn't printed it | Taken out of the architect's container (the address is plain today); the others not checked | Not known | **No.** plang doesn't know that a text another program prints holds a key |
| 3 | 2026-10-26 | OpenAI and TypeSafe, the first 60 characters of each | doc2 ran a plang goal, `write out %!llm.setting.key%`, to check the docs' claim that a key is never printed. It was printed | doc2's session log | "Later" (Ingi) | **plang did it.** The key's setting was marked secret, but reading the key itself gave a plain text. On `sensitive` the same step writes `****` (run) |
| 4 | 2026-12-24 | OpenAI, whole | A C# probe of the codeanalyzer's sent `%!llm.setting.key%` to a fake server in memory and printed what the server got. It had set no key of its own, so plang took the container's real one from the environment | The codeanalyzer's session log | No (Ingi, 2026-12-24) | **Half.** What the goal shows of its own request is `Bearer ****` (run). The server gets the real key, as it must, so a fake server that prints what it gets still shows it |
| 5 | 2026-12-24 | GitHub, whole | A C# test of the coder's compared the whole environment a started program got. It failed, and the message printed what it got | The coder's session log. Not in git's history | No (Ingi, 2026-12-25) | **No.** The test runner printed it, not plang, and the environment of a started program is plain text to plang too |
| 6 | 2026-05-23, 2026-06-20 and 2026-06-21 | GitHub, the same token each time | A git command that lists the remotes printed the address, and the token stood in it, as in row 2 | Three of the docs bot's session logs | Not known whether that token is still in use. The address in its container is plain today | **No**, as row 2: a goal that runs `git remote -v` gets the same text back |
| 7 | 2026-10-13 and 2026-10-20 | GitHub, whole, the token still in use | A git command that names the remotes printed the address with the token in it, as in rows 2 and 6 | Two of the codeanalyzer's session logs. Not in git's history. The address in its container is plain today | No (Ingi, 2026-12-25) | **No**, as row 2 |
| 8 | 2026-05-26 and 2026-05-29 | GitHub, the token still in use | `git remote -v` printed the address with the token in it | Two of the test designer's session logs. Not in git's history. The address in its container is plain today | No (Ingi, 2026-12-25) | **No**, as row 2 |
| 9 | 2026-10-15 | OpenAI, the key still in use | A Python line read all rows of a test app's settings file (`.data/setting/data.sqlite`), and the key stood there as readable text. How it got into that file isn't known | The test designer's session log. The file isn't in git, and no file in its workspace holds the key now | No (Ingi, 2026-12-24) | **No.** Read by plang, a setting's key is `****`, but its settings file holds it as readable text, so any other program can read it there. That waits for the encryption branch |
| 10 | 2026-07-05 | OpenAI, whole | The coder checked in bash whether a key was set, with a line that prints the key itself when there is one | The coder's session log | No (Ingi, 2026-12-24) | **Yes, on `sensitive`**, as row 1: a goal can ask whether the key is empty, and shown it is `****` |
| 11 | 2026-07-21 | OpenAI, whole | Probably a listing of the environment | The coder's session log | No (Ingi, 2026-12-24) | **No**, if it was that |
| 12 | 2026-09-27 | GitHub, whole | Probably the git address, as in row 2 | The coder's session log | No (Ingi, 2026-12-25) | **No**, as row 2 |
| 13 | 2026-10-02 | OpenAI, whole | The text plang writes for the llm in a build lists every setting with its default, and the llm key's default was the container's real key. A C# test wrote that text to a file and `git diff` printed it. A build with that code would have sent the key to the llm; whether one ran isn't known | The coder's session log. Fixed four minutes later, before it was committed, and not in git's history | No (Ingi, 2026-12-24) | **plang did it.** Since then a secret setting is listed with its name and type only. The same command on `sensitive`, with a made-up key, shows no key (run) |
| 14 | 2026-05-30, 05-31, 06-04, 06-22 and 10-13 | GitHub, the token still in use | `git remote` printed the address with the token in it | Five of the tester's session logs. Not in git's history. The address in its container is plain today | No (Ingi, 2026-12-25) | **No**, as row 2 |
| 15 | 2026-05-24 and 2026-06-18 | GitHub, the token still in use | A command that read git's remotes or settings printed it | Two of the builder's session logs. Not in git's history. Its git settings are plain today | No (Ingi, 2026-12-25) | **No**, as row 2 |
| 16 | 2026-12-23 | OpenAI, whole | Written to a file, not shown: C# test runs left two settings files in `/tmp` with the container's key in them. That the test took it from the environment is the builder's reading | Nowhere: the builder removed both | No (Ingi, 2026-12-24) | **plang wrote it**, as it should a key it is told to save, and readable, as in row 9 |

## What they have in common

Every one of them is a key that stood as plain text in a bot's container: in the environment, in an address, or in a settings file. Whatever ran there could read it, and one print was enough. None came from the vault.

So the surest fix isn't in plang: no key in a container's environment or in an address. A key fetched from the vault when it's needed, or held in plang's own settings, isn't there for the next program to print. Rows 1, 4, 5, 10, 11, 13 and 16 had the key from the environment, and most likely row 3 too, rows 2, 6, 7, 8, 12, 14 and 15 from an address, and row 9 from plang's own settings file, which needs encryption before it's a safe place.

## What plang stops, and what it doesn't

Stops, on `sensitive`:
- A key asked for secretly, or held by a setting, is a `sensitive`. It is `****` in what is written out, in debug, a trace, a snapshot and an error.
- It is sent only when the step names it. Inside something bigger it stops the step and says which field.
- The two keys plang takes from its environment itself, OpenAI's and TypeSafe's, are `sensitive` from the start (by reading). The environment they came from isn't: see below.

Doesn't stop:
- **A program plang starts.** plang asks before it starts one, but then it gets plang's whole environment, keys and all, and what it prints is a plain text, so a goal that runs `printenv` shows every key (run by security, made-up variables). `with a clean environment` gives it none of them, but that is no wall: on Linux the program can still read them from plang's own process (run).
- **A goal that reads the environment as a file.** `copy //proc/self/environ to env.txt`, then `read env.txt` and `write out`, printed all of it, after one permission question for the first step (run). The first version of this file said a goal can't.
- **A server that sends back what it got.** A goal sends the key as a header, the answer is a plain text with the key in it, and `write out` shows it (run). It's row 4 from a goal.
- **A dll a goal loads.** It sees the environment too (by reading).
- **C# tests of plang itself.** They are not goals, and they see the container's environment.
- **Another program that reads plang's settings file.** The keys stand there as readable text until the encryption branch (row 9).
- **A secret read back from a `.plang` file** (`sensitive` decision 97, waits for the file format).

## Looked at, and not a leak

- **A Chrome profile on `main`** (`Tests/WebCrawler/chrome`, 663 files, committed in 2024 and 2025, gone from runtime2). The architect counted its rows: no cookies, no saved logins, no history, no cards, no signed in account. A Google-shaped key stands in two of its files, most likely Chrome's own, which every copy of Chrome holds (not checked).
- **git's history** holds none of the keys above (four bots counted, each for the keys it has).

Asked, 2026-12-25: the coder, the codeanalyzer, the builder, the tester, security, the test designer and docs. Security knows of none. What can't be found by counting: a key replaced since, or a short part of one.
