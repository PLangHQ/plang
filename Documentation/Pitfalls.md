# Pitfalls

Things that cost people time when writing plang, each with the wording that works. Every entry was built and run on the
current runtime. When a fix lands, its entry is removed.

## First: check what a step became

A step is mapped to a module and a function when it is built, and the step text does not show which. After every build of a
new or changed step, open `.build/<Goal>/NN. step.pr` and read `ModuleType` and `Function.Name`. A step that "works once" may
be a different module than you meant: an http get instead of a goal call, a math expression instead of a date difference.

## Steps that build to the wrong thing

| You write | What happens | Write instead |
|---|---|---|
| `- if %x% is empty, set %x% = 1` | does not build: a one-line condition can only call a goal, end the goal or throw | the action as an indented step under `- if %x% is empty then`, or `- set default value %x% = 1` |
| `- read file "/x.jsonl", write to %t%` | read as JSON lines, not as text | `- read text file "/x.jsonl", write to %t%` |
| `- execute sql "VACUUM INTO '%path%'"` | usually built as the parameter `@path`; a build that leaves `%path%` in the sql text is refused when it runs, `VariableInSql` | the parameter yourself: `- execute sql "VACUUM INTO @path", @path=%path%` |
| `- execute "VACUUM"` with `ds: "contracts/%item.id%"` (a data source name with a variable in it) | built as running on a connection string (`ExecuteByConnectionString`), with the data source name as the connection string: it fails when it runs | `- execute sql "VACUUM" on data source "contracts/%item.id%"` |
| `- get %base%%page%, write to %r%` | can be built as setting `%r%` to the joined text: no request is sent | `- send http get request to %base%%page%, write to %r%` |
| `- select json_extract(%line%, '$.type') as type from app limit 1, ...` | a variable inside an sql function can be built as a column of the table (`json_extract(name, ...)`): it fails with `malformed JSON` | give the parameter yourself: `- select json_extract(@line, '$.type') as type from app limit 1, @line=%line%, return 1 row, write to %ev%` |
| `- return "ok" as %result%` | sometimes built as setting `%result%`, and the goal returns nothing | `- set %result% = "ok"` then `- return %result%` |
| `- sign %x%` / `- verify signature %s%` | can be built in the cryptography module (a token or a hash check), not as an identity signature | `- [identity] sign %x%, write to %s%` and `- [identity] verify signature %s%, body %x%, body is required, write to %v%` |
| `- tell peer id %ep% to Message, text: %t%` | a goal named like a kind of message is built as a private message (`SendPrivateMessage`), not as a call to that goal: nothing reaches the peer and `%res%` is empty | `- tell peer id %ep% to call goal Message, text: %t%, timeout 30 seconds, write to %res%` |
| `- terminal "claude", parameters [...], on output line call OnLine, write to %t%` | can be built as `start terminal` (`Start`): the program is stopped as soon as the goal ends, with no error, so it seems to do nothing | say that it waits: `..., on output line call OnLine, wait until it has ended, write to %t%` |
| `- stop process %bot%` | can be built as ending the app (`EndApp`): the whole app stops, not the program | say which program: `- stop the program %bot% that start terminal started` |
| `- terminal ..., on error call Failed` (or `on error ignore`), on the same line or on its own line under the step | can be built as `on error line call Failed` as well: Failed runs for each line on standard error (git writes progress there, so a git fetch that worked "fails"). The same text can build either way | the terminal step in a goal of its own, and the handler on the call, which has no `on error line`: `- call goal Fetch, on error call Failed` |
| `- append to file "/log.txt", content "%x%\n"` or `- set %nl% = "\n"` | `\n` is a sign, not what you mean: it can be built as a new line, as the two characters `\` and `n`, or left out | say what you mean: `- append %x% to file "/log.txt", with a new line after it` and `- set %nl% to a new line character` |
| `- select ... where name like '%nn%'` (letters between two `%` signs) | `%nn%` is read as a variable: the sql becomes `like '%' \|\| @nn \|\| '%'` with an empty value, or keeps `'%nn%'` and still matches nothing. Either way the count is wrong and nothing fails. `'\%nn\%'` does not help | the part as a parameter, the `%` signs joined around it in sql: `- set %part% = "nn"` and `- select ... where name like '%' \|\| @part \|\| '%', @part=%part%, ...` |
| `- if (%toDate% - %Now%).TotalDays > 0 then` (a calculation inside a condition) | builds, then fails when it runs: `Object must be of type String` | the calculation in its own step: `- set %daysToEnd% = (%toDate% - %Now%).TotalDays` then `- if %daysToEnd% > 0 then` |
| `- set %p% = {"html": %html%, "subject": "Hi %name%"}` | a field with text and a variable in it makes every text in the object be read again for variables, so a value holding `%3A%2F...` (an url encoded link) loses the parts between `%` signs | make the text first, then use whole variables: `- set %subject% = "Hi %name%"` and `- set %p% = {"html": %html%, "subject": %subject%}` |

A step keeps what it was built as until its text changes, also after a new runtime version, and it runs as it did. A fix
in how a kind of step is built reaches a step that is built after the fix.

## Values and methods

- **A method argument is a literal.** Write it in double quotes: `%s.Split(";")%`, `%lines.Split("\n")%` (a new line).
  In single quotes `'\n'` is not a new line. Calls can be chained: `%line.Trim().Split(" ")%`. A variable or another call
  cannot be an argument: `%p.Substring(p.LastIndexOf("/"))%` does not work; work it out in its own step first.
- **`terminal ..., write to %t%` is the process; its output is `%t.output%`.** `%t.error%` is standard error and
  `%t.exitcode%` the exit code. The line break after the last line is not part of the output, so it can go into a path,
  a name or a comparison as it is; `Split("\n")` gives the lines:
  ```plang
  - terminal ls /srv/app/releases, write to %ls%
  - go through %ls.output.Split("\n")%, call Release name=%item%
  ```
  A step built before 0.1.19.164 wrote the output itself to the variable and keeps doing so. When the step is built
  again, `%t%` written as text is `process ls (1234), exited 0`: change it to `%t.output%`.
- **A select with one column and `return 1 row` gives the value itself.** `select task as name ..., return 1 row, write to %v%`:
  `%v%` is the task, `%v.name%` is empty. The same goes for `select count(*) as n`.
- **`==` ignores case.** `if %a% == "hello"` is true for `Hello`. Add `, case sensitive` when case matters:
  `- if %a% == "hello", case sensitive then`.
- **`contains` on a list tests part of each item.** `if %list% contains "app"` (and `is in`) is true for a list holding
  `apple`. To test for a whole item, compare each one:
  ```plang
  - set %found% = false
  - go through %list%, call IsItem

  IsItem
  - if %item% == %wanted%, case sensitive then
      - set %found% = true
  ```
- **A new id is `%!GUID%`.** `%GUID%` is empty.
- **A variable with a dot inside quotes stays text.** `set %q% = "%hook.field%"` gives the text `%hook.field%`. Leave the
  quotes off: `set %q% = %hook.field%`.
- **One line of json, for a `.jsonl` file, is `%o.NoFormatting()%` inside the text.**
  `- append "%o.NoFormatting()%" to file "/log.jsonl", with a new line after it`. `append %o%` and `set %line% = %o.NoFormatting()%` write the
  object over several lines.
- **A password hash is checked with `verify`, never with `==` or in sql.** `hash password` gives a different hash each time
  (bcrypt), so `where hash = %h%` never matches: `- verify %password% against hash %stored%, write to %ok%`.
- **A secret never goes in the step text.** The text of every step is sent to the llm when it is built and kept in the llm
  cache. Read it from `%Settings.X%`, a file or a parameter.
- **A template does not escape html, and the `json` filter does not either.** `{{ x | json true }}` writes `<b>` as real html,
  so a value that came from outside (a url, a form, an error message, a step's text) runs as markup or script in the page.
  Write `{{ x | html.escape }}`, and `{{ x | json true | html.escape }}` for json, on every value that is not your own html.

## Variables between goals

- **A goal you call and wait for shares the caller's variables.** What it sets, new or existing, is there when it returns.
  A goal started with `dont wait` gets a copy: what it sets is not seen by the caller.
- **`load %x%, set as "y" if empty` replaces a value the caller passed in.** `load` reads `%x%` from the app's data store and sets
  what it finds, or the default, whatever the caller gave. For a
  default on a parameter, write `- set default value %model% = "haiku"`; it keeps a value that was given.
- **`on error call goal X` goes on after the failed step.** X runs, then the next step. To stop, have X end the goal or throw
  ([Error handling](./ErrorHandler.md)).

## When a transaction ends

A transaction ends at `end transaction`, or else when the goal that began it ends. It is **committed** when that goal ends
normally: after its last step, with `return`, with `end goal` (also `end goal and previous`), and when a step's error was
handled (`on error ignore`, `on error call X` that does not throw). It is **rolled back** when the goal gives an error back
that nothing handled: a `throw error`, or a failure in a goal it called. Before 0.1.19.246 a goal that ended with `return` or
`end goal`, or that had a handled error, rolled back what it had written, unless it had an explicit `end transaction`.

The commit is at the end of the goal, so a response that a step has already sent can reach the caller before the commit. Put
`end transaction` before the step that answers when the caller reads the data at once.

## A transaction over several databases

`begin transaction on data sources "users/%userId%", "analytics"`: only the first may be a path or hold a variable; the
others need plain names, which is what sql calls them.

Such a transaction is not atomic: the databases are in WAL mode, where SQLite commits each file on its own, so a
process killed during the commit can leave one written and the other not. Do not rely on it for two halves that must
agree, e.g. a booking and its payment: keep them in one database.

## See also

- [Writing goals that behave](./WritingGoals.md)
- [Building plang code](./Building.md)
- [Settings](./Settings.md): a missing setting when no one is there.
