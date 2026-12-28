# two-answers

Bugs where a step gives a wrong result, or loses something, and says nothing. Most were found by one sweep (`.bot/permission-gate/codeanalyzer/compound-names.md`): two pieces of code answer the same question, and answer it differently.

**Two hours**, started 2026-12-28 when the coder begins. The list is in order: when the time is up, what isn't done goes back to `.bot/architect/backlog.md`, and Ingi is told.

## How we work on it

1. Only what's here. Another find goes to the backlog in one line, unless this branch caused it.
2. The test designer writes `append`'s plang tests first. The rest are small: the coder writes each one's test, and sees it red before the fix.
3. One review, at the end. The auditor isn't called. Security reads two places, since items 2 and 9 turned out to touch the permission gate: a folder moved over another, and the redirects of `exists` and `stat`.
4. The builder measures `append` before its teaching is settled.

## The list

| # | What the developer writes | Today | After | Where |
|---|---|---|---|---|
| 1 | `append %line% to log.txt` | builds as `file.save`: the file is replaced (10 of 10, built and read) | the text is added at the end | new action `file.append`, below |
| 2 | `move 'data' to '//mnt/data', overwrite`, a folder to another disk | the old folder there is deleted, then the move fails (read) | the folder is moved; when it can't be, what was there still is | `type/item/path/file/this.Operations.cs`, `Transfer`; `file/filesystem/this.cs:593`, `Move` |
| 3 | `set %list[1.5]% = "x"` | writes element 1 (run in part) | an error that says an index is a whole number | `type/item/number/this.cs`: `ToInt32` cuts what `Clr` refuses |
| 4 | ~~a date or a number inside a value, on a machine set to Icelandic~~ | **struck:** the coder set the culture to is-IS and ran it, and the file says `1.5` and reads back the same; `Str` is only handed text or bytes | | |
| 5 | an llm step that raises its token limit, with a cached answer | the short answer comes back from the cache (read) | asked again | `module/llm/code/OpenAi.cs`, `ComputeCacheKey` leaves out `max_completion_tokens` and `top_p` |
| 6 | `verify %file% hash "<hex>"`, the right one | false, no error (run) | true | `module/crypto/code/Default.cs`: reads base64 alone, where `hash.Create` reads all three forms |
| 7 | `%text.maxlength(1)%`, an emoji first in it | half a character (run) | whole characters, counted as `length` counts them | `type/item/text/this.cs`, `MaxLength` |
| 8 | `as image/gif strict`, a png | refused at the first read, taken at the next (run) | refused each time | `type/item/image/this.cs` keeps the bytes before it checks them |
| 9 | `if 'https://…' exists`, an address that redirects | no, while `read` follows it (read) | yes, as `read` | `type/item/path/http/this.cs`, `Exists` and `Stat` go past `Send` |
| 10 | `get https://…` with a size limit | the whole answer is taken, then refused (run); a stream with no newline has no limit (read) | stopped at the limit | `module/http/code/Default.cs` |
| 11 | a stream's goal that fails | only the System's error channel hears of it (read) | reported where the step's own errors are | `module/http/code/Default.cs`, `Channel.Report` |

An item marked *read* hasn't been seen to happen: its test is red first, or the item is struck and I'm told.

In 3, 4, 7, 8 and 9 the code is in the locked core: behaviour only, no new member.

## `file.append`

```plang
Start
- append "started" to log.txt
- append %order.id% to log.txt
- append line "done" to log.txt
```

- `Path` and `Value`, as `file.save` has them. It answers the path.
- A file that isn't there is made. The value is written as `save` writes it into that file, at the end of what is there.
- To a url it's a POST, as the path's `Append` is today.
- `path.Append` takes a `string` today and no action a step can call uses it. It takes the action whole, as a channel's `Ask` does, in place of the string: a change on the locked core, with Ingi's yes (2026-12-28, decision 5). The disk's own `Append`, under it, stays as it is and takes text, so bytes that aren't text (a picture) are refused with an error that says so.
- What `save` does to a value before it lands (a secret judged, the value opened and written in the file's format) is private in the file's channel, `channel/type/file/this.cs`. `append` needs the same, so the channel gets one internal member both go through, handed the value and what to do with its bytes (Ingi's yes, 2026-12-28, decision 6).
- **A `.json` file is an error here:** a second value after the first leaves a file that isn't JSON. The error says that `append` can't add to `.json` yet, and names `.jsonl`. Its real meaning, adding to the list in the file, is the next branch, `json-append` (Ingi, 2026-12-28, decision 7).
- The screen's window calls the string `Append` for three `.jsonl` files (`module/screen/type/screen/window/this.cs`); what lands in them stays the same.
- **`Prefix` and `Postfix`, each a text, on the action** (Ingi, 2026-12-28): what is written before and after the value, any text: a line break, a dash, an emoji. Neither is given by default, so `append "done" to log.txt` adds exactly the text, and two in a row give `starteddone`. `append line "done" to log.txt` is `Postfix="\n"`, and `append "done" to log.txt, with " - " before it` is `Prefix=" - "`. Both are `[Implied]`, since the step says "line" and not the break itself.
- Prefix, value and postfix land in one write. A secret in the value is judged as the value alone.
- `file.save`'s description says that it replaces what the file holds.

Plang tests, in words, at `test/plan/two-answers/module/file/append/`: added after what is there; made when it isn't there; twice in a row, one word; `append line` twice, two lines; a dash before what is added; `add %x% to the end of log.txt`; `save` still replaces.

## Not in this branch

**A question that waits for its answer.** It stood first on the list: an event asks "are you sure?", and the file would be deleted before the answer comes. Reading the code for this plan showed that no program can meet it today. Only a message channel answers later (`channel/type/message/this.cs`), nothing in plang is one yet, and on a console the run waits for the answer. It's a change on `data`, asked about in some 460 places, so it belongs with the first channel that answers later, the web's. It has its own entry in the backlog, with what was found.
