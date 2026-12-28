# coder: two-answers

**Version:** v1. The plan is the architect's, `.bot/two-answers/architect/plan/start.md`; these are its items 1 to 11.

## What this is

Places where plang gave one answer and meant another: a step that replaced a file it should have added to, a right hash
that was called wrong, a list index that was cut to a whole number, and others like them. Each now does what the step says,
or says why it can't.

## What was done

| # | Now | Where |
|---|---|---|
| 1 | `file.append` adds a value at the end of a file, between a `Prefix` and a `Postfix`. The value is written as `save` writes it there. Bytes that are no text are refused | `PLang/app/module/file/append.cs`, `path.Append(action, context)`, `channel/type/file/this.cs` (`Use`) |
| 2 | A folder moved to another disk is copied whole and then taken away. When a move fails, what was at the target is put back | `path/file/filesystem/this.cs` |
| 3 | A number with a fraction is refused where a whole number is needed | `number/this.cs` `ToInt32`, `ToInt64`; `list/this.cs` |
| 4 | Struck: with the machine set to Icelandic, a number and a date come back the same today | none |
| 5 | An llm answer is kept for its token limit and top-p too | `llm/code/OpenAi.cs` `ComputeCacheKey` |
| 6 | `verify` reads a hash as hex, base64 or `sha256:<hex>`. An algorithm the text names is the one used | `crypto/code/Default.cs` |
| 7 | `maxlength` cuts at whole characters | `text/this.cs` |
| 8 | An image that breaks its strict kind is refused at each read | `image/this.cs` |
| 9 | `exists` and `stat` follow a redirect, asking permission at each address as `read` does | `path/http/this.cs` |
| 10 | An answer is stopped at `MaxResponseSize`, and so is one line of a stream | `http/code/Default.cs` |
| 11 | A stream's or a progress goal that fails is reported on the actor's own error channel | `http/code/Default.cs` `RunCallback` |

Things to know:
- A changed cache key means an llm answer kept before this is asked once more.
- Only a download has a lowest speed (1 KB a second over 30 seconds, `http/code/body.cs`). Any other request is stopped by
  its step's timeout (decision 8).
- A folder moved to another disk is taken away entry by entry, only what was copied, each with its own folder held
  (`filesystem.Take`), never by a recursive delete. What came meanwhile stays, and the step's error names the hidden
  `.part` folder it is in; the move itself is done. **Still open:** the folder that was at the target (`kept`) is still
  taken away by a recursive delete. It needs the list of asked entries as an argument on `Move`, a locked surface, which
  waits for Ingi's yes (decision 9). Until then the branch doesn't merge.
- A stream's message over `MaxSSEBufferSize` is reported on the actor's own error channel too.
- On Windows and macOS a folder still can't be moved to another drive, but what was at the target stays.

- `append` to a `.json` file is an error (`JsonNotAppended`) that names `.jsonl`, and the file isn't touched (decision 7).
  The branch `json-append` replaces it.

## Code example

```
- append "done" to 'log.txt', with " - " before it
```

```csharp
// one member of the file channel, used by save and by append: the value judged, opened and written in the file's format
Use(data, content => Path.Write(place, content, overwrite: true, data.Context), ct)
```
