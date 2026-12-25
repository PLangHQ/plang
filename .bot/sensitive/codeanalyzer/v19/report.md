# sensitive — codeanalyzer v19: 80fba9e53 (105, 106) — PASS

Patterns: the value answers; one door (the writer's `Sensitive` hook is the one stop, for every format).
No new OBP finding: `View.Bare`, `unsecret`, `Sends` and `HoldsSecret` come out, and nothing replaces them.

## Checked

| Question | Result |
|---|---|
| Does a secret get out? 60 sends in each of 16 shapes | 0 of 60 in every shape |
| Request bodies against f49690425: 9 values × 11 content types (charset utf-16, iso-8859-1, a nonsense one, unknown type) | byte for byte the same; the plang rows differ only in timestamp, nonce and signature |
| Failing and secret bodies: 16 values × 5 types × http/https | same key, status, message and wire as before (ids and times aside), though the body channel's own `catch` went |
| `%forms.random%`-style values with secrets among them: archive ×200, page writer ×300, parent link ×200 | 0 writes holding the secret; what is looked at is what is written |
| An archive that stops midway (`To=`, gzip and brotli) | no half file left, before and after |
| `View.Use` → `View.Out` at archive Pack, window post, window call, parent link | 14 of 24 `SensitiveLeavingTests` red, every one of the four sites |
| A step writing to a program's pipe (105's claim) | `channel=%program.pipe%` and `channel="pipe"` answer ChannelNotFound; the program got nothing |
| C# sweep, `--force`, load ~10 | one red, the long-standing `ATeachingFileThatCantBeRead…` |

Not run: the bench (the diff only takes a branch and an indirection out), `plang --test` (the builder runs the llm
tests live).

A named secret over plain `http` is sent, before and after: the flag governs redirects only (77).

## Not a finding of this branch (backlog)

`archive.pack … To=<a file that exists>` that fails removes the file that was there
(`module/archive/code/Default.cs:53`, `to.Delete`, 43add1730). The write has by then already written over it. The
branch doesn't touch the file. A secret inside is one more way for a pack to fail.

## Verdict: CLEAN
