# from-outside: the log

The plan is `plan/start.md`. It waits (23).

## Replaced decisions

| Was | Replaced by | What changed |
|---|---|---|
| 1: a goal from another app doesn't run, ever | 12 | it still stops in this branch, but only until the service actor is there |
| 8: the types that have the mark | 15 | `table`, `code` and `type` added; path and url come in as a text |
| 11: asked in `View.Reader` | 16 | asked where a slice written for others is first opened |
| a snapshot from somebody else can be looked into (the first plan, the architect's) | 17 | it isn't opened |
| test 17: an answer nobody opened goes on as it came | `signature-bytes` 13 (2026-12-31) | not one that holds a `variable`: it can't be sent on, saved or stored. A `variable` from outside is refused since then, by its own reader and with no `[In]` |

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | ~~A goal from another app doesn't run~~ (12) | Ingi, 2026-12-26: "Yes you are correct, exclude goal" |
| 2 | A file, and a directory with it, is refused; its content is what one sends | Ingi: "Ok" |
| 3 | A url comes in as a text with its address | Ingi: "Ok on url" |
| 4 | A path does the same | the architect; Ingi: "url is also path just fyi" |
| 5 | An allow list, not a ban list | Ingi's idea |
| 6 | Each type says it itself | Ingi: "Yes" |
| 7 | The door decides, never the signer; `.plang` files are held to the rule too | security's find (`a9ed7dad7`); Ingi was shown it as the line for `createUser` |
| 8 | The types that have the mark (15) | security's list; shown to Ingi |
| 9 | A content type names a type as a row does, and is held to the same rule | the architect, from 1 and 5; the codeanalyzer's find |
| 10 | Content is never written under the name of what refers to it, so nobody's json picks a file. Moved to `kept-values` | the architect; security's rule (v5) |
| 11 | The type that gets made is asked, not the name on the row (where: 16) | the architect; security's find (`b9ad242c1`) |
| 12 | **Code that isn't from a `.pr` of ours runs as the service actor,** and a step can't say otherwise. Not in this branch: until then a sent goal stops | Ingi, 2026-12-28: "any code that is executed dynamically that is not in from a PR file that runs as a service" |
| 13 | **A step that calls a goal by a name in a variable lists the goals it may call** | Ingi, 2026-12-28: "Yes, I think we have to define the allow list on the goal names" |
| 14 | A name and a goal are two things with two rules: a name has to be on the list, a goal's steps are the service's | Ingi, 2026-12-28: "One is sending the goal name, and one is sending a goal type, which then contains some steps" |
| 15 | `table`, `code` and `type` have the mark too | the architect, 2026-12-28; the coder's check, 3 and 4 |
| 16 | **Asked where a slice written for others is first opened.** The program's own values are read through `View.Reader` in the same view, so there it would refuse them | the coder's check, 1; the architect, 2026-12-28 |
| 17 | A snapshot from somebody else isn't opened | the architect, 2026-12-28 |
| 18 | The mark is needed though the service actor is coming, and `file` doesn't get it: the service actor covers code that is sent, and a file is no code; our own step opens it, as the user | the architect, told to Ingi 2026-12-28 |
| 19 | The first plan is cut in two: what is lost or changed when a value is saved or sent is `kept-values`, right after this one | the architect, 2026-12-28 |
| 20 | **The list takes folders too:** every goal in one is allowed | Ingi, 2026-12-28: "allow some specific folder. So all goals in that folder would be allowed" |
| 21 | The name picks from the list, and no other goal is looked for: whoever sends it knows nothing of our folders | the architect, told to Ingi 2026-12-28 |
| 22 | On security's read of the plan (by reading, dd6a2147f): the name is read once; no variable in the list; a template mark from outside counts for nothing; `type` comes in as a text (replaces 15 for `type`); a sent identity is a claim; the tests 10a, 10b, 13a to 13c. The snapshot does open such a slice, since it's written in its own view, so 17 in the tests holds | security; the architect, 2026-12-28 |
| 23 | **Part 2 waits,** to be talked through with the service actor. Part 1 (13, 20, 21, and of 22 what is about the list) is the branch `allow-list` | Ingi, 2026-12-28: "I'm not sold on this yet", then "So this branch is basically only adding a allow list to call goal" |

## Open

- `[In]` on types and `type.In`: Ingi isn't sold. The question behind it: how is a sent file, or a list of them, kept from opening ours, when it's our own step that opens it?
