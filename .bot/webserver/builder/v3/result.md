# webserver, builder v3: stage 2 run 2

## Built
The 16 tests and `ANumberInThePath`: all 17 `.pr` are the builder's, built in a throwaway app at the same
paths and copied unedited. The first run with the keys went as expected.

## Measured, three times each, live (all 3 of 3)

| Step | Built as |
|---|---|
| `set cookie "theme" = "dark"` | `response.cookie` |
| `set cookie "session" = %id%, expires in 30 days` | `response.cookie`, `Expires=30d` |
| `set cookie "cart" = %cart%, same site strict, readable by script` | `response.cookie`, `Site=strict`, `Readable=true` |
| `set response status 201`, `set response header "X-Shop" = "open"` | `response.set` |
| `redirect to "/login"` | `response.redirect` |
| `before request, call LoadUser` | `on.event` on `%!webserver.request.on.start%`, before |
| `before request to /order/**, call Guard` | `on.event` on `%!webserver.request["/order/**"].on.start%` |
| `after request, call SaveRequest` | `on.event`, after |

## Two steps built wrong, now 3 of 3

**`write out file "terms.pdf"`** built as `file.save(Path="terms.pdf", Value="")` (it would empty the file),
or as `output.write(Data="terms.pdf")` (writes the name). It had built right 3 times in stage 1.
In the prompt: the decider listed `file.save` alone, so the writer never saw `output.write` or `file.read`;
neither pick question mentioned writing a file out.
Taught in: `builder/llm/decider.json` (`output.write`, `file.read`), `file/read` and `file/save` descriptions,
`output/write.examples.md`. Now `file.read; output.write(Data=%!data%)`. The decider is still unsure of
`file.read` there (0.57 to 0.75), which the `.pr` carries as a warning.

**`set %!webserver.setting.request.timeout% = 1 second`** failed 3 of 3: the writer wrote `1s` (refused as words
the step doesn't have), then `1 second` (a duration can't parse it) or nothing.
Taught in `variable/set.notes.md`: a length of time written in words is written `PT1S`.

## The plan's tests: 31, 29 pass, 2 red (both C#, asked in `verdict.json`)

1. `error/throw/OnlyANumber`: `%failure.id%` isn't readable.
   `%failure.id% isn't there: %failure% (a error) has no 'id'`. `write out %failure%` shows the id in its json,
   and `.message` and `.createdUtc` read. The plan says the visitor's number is the error's own `id` (94).
2. `output/write/AsWhatItIs`: `assert %page% contains "made-up page"` fails on a received html page.
   `%page!type%` is `code<html>`; `item.Contains` answers false (`type/item/this.cs:613`) and I found no
   override under `type/item/code/`. It answers false with no error.

## Two test goals reworded (they built right and failed when run)

- `AfterRequest`: `assert %saved.status% contains "200"` → `equals 200` (the status is a number).
- `QueryAndBody`: `assert %answer.data.from% is empty` → `check if variable %answer.data.from% is set, write to
  %mixed%` and `assert %mixed% is false` (reading a field that isn't there is an error, not empty).

## Pinned tests
`pick_golden.json` and the file page in `module-reference-generation.md` re-pinned; the diffs are the new
sentences only. `PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests`, `TypePageTests`
green. `ModulePageTests`: 7 of 8, `ATeachingFileThatCantBeRead_…` red as in the coder's baseline.

## Not run
No `./dev.sh full` and no whole `plang --test`: the change is teaching, pins and test goals, and the coder's
gate stands for the C#.
