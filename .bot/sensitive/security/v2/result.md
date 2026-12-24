PASS: no secret left by a door the decisions close. Two Low and one note, for the architect.

# security v2: the full pass on `sensitive` (code d105caf2c, head 532fefb05)

Base for comparison: runtime2 d200c5ae4, built beside it. Made-up secrets, local request loggers. No mutations, no
production edits.

## Findings

### 1. Low: a setting filled from a variable sends every secret inside it

    set %!http.request.setting.defaultheaders% = %form%      (%form% = {user, password as sensitive})
    get https://any.example/

The server gets the headers `user: bob` and `password: <the characters>`, on every request the app makes (run). The
same `%form%` on the step (`headers=%form%`) stops. `%!terminal.setting.environment%` does the same for a program
(run). A setting's **entry** that holds one inside (`{x-data: %form%}`) stops, as does a text built from it.

This is 53 as worded ("named by the step that wrote the setting"), but the step named `%form%`, not the secret. **Is it
meant?** To close it: judge the setting's value when it is set, or ask at the send whether the entry was written as
the secret. runtime2 does not have it: it sends `****`.

### 2. Low: a `.plang` file nobody has looked into is its raw bytes, secrets and all

    save %password% to pw.plang
    read pw.plang into %m%
    write out %m%                         → the characters (runtime2 has no characters in the file: ****)

Also, for a file holding a dict with a secret (a received message): `save %m% to x.json` (or `.txt`, `.plang`), a
request with `body=%m%`, and `set %t% = "got %m%"` (then a plain text, and sent as one) all carry the characters
(run). After any member is read (`%m.n%`), the same steps show `****` or stop (run). So what comes out depends on
whether the value was read, which 46 and 10 set out to end; and 72's "plang's unread bytes into plang only" doesn't
reach a file reference.

It needs the characters to be in a file already. plang writes them there only for a secret named by itself (20): a
received message can't be saved (`m.p is a secret`), and `{"k": %pw%}` can't either. The same over http
(`application/plang` answer) is safe in every row (run). runtime2 prints a hand-made file the same way.

Either a file is its bytes (say so in the decisions), or a plang file's content goes through the same judging as an
unread slice. I'd accept the first for now.

### Note: a secret as an llm message's `role` or `images` fails with a C# cast

`ServiceError | InvalidCastException: cannot lower a sensitive(...) into String`. No characters in it, and nothing is
sent. 86 says plang's own error, "never a C# cast". (run)

## What held (run unless marked)

- **Redirects (77, 79, 81):** secret header dropped to another port and another host name, stays dropped on the way
  back (A→B→A) and after A→A→B; kept same-origin. 307, 308 form, 302 on PUT, `save` 307 and 302 stop, naming the origin
  only; 303 and 302 on POST follow with no body; `download` drops the header; `!Url` keeps the step's address when the
  server echoes the key. http→https not run (no TLS here).
- **One send's view (70, 73):** a secret named and also inside something else in the same step stops, in either order,
  through a list in a variable, and between header and body. A dotted `%form.password%` is sent.
- **A setting changed later:** headers set from a variable keep what it held when set.
- **Sinks:** template (`****`; json template and filters stop), snapshot (no characters), llm messages (`****` for a
  named secret, inside a dict, in a system text, a schema, an unread received message), `base64`, `archive.pack`,
  `join`, `sign`, `assert`, `throw`, errors for an unreachable server or a bad url with the secret in path, query or
  host, `--debug` with a typed secret (nothing in the log or any file), a failing test's report (only the source text).
- **What a send keeps:** `!Url`, `!RequestHeaders`, the response saved as json and plang: no characters.
- **A received message with a secret** (over http): show is `****`; save, relay, hash, sign, header stop.
- **Stored settings read in the next run (v1's High):** closed; save, box, request and snapshot stop or show nothing.
- **Earlier tables:** two secrets hash differently; verify takes its own and no other; the mask's digest is refused;
  salted texts differ; `==` exact; `contains` stops on both sides; no order; the llm key prints `****`; the settings
  written whole don't hold it. A key saved by naming it goes to the file (20).
- **View.Option:** a step's program parameters and environment with a secret inside stop.

## By reading only

- The window's two and the parent link's directions write in `Bare` (`window/type/window/this.cs`, `parent/this.cs`,
  `display/this.cs`): no browser and no parent here.
- `look.IsPlain`: a row's type must be an object naming a harmless type (a bare string type is refused by the reader),
  `property` rows are read, `sensitive` isn't harmless. plang's own writer types a secret as `sensitive`. I found no
  way past it.
- 88: the other list options that grant or fence (`terminal` Read, Write, Delete) stay held when anything is named, and
  a dict is no path. `permission.give` Verbs and `verify` Contracts stop, as the codeanalyzer found.
- A tool's result is an llm message (41). `upload` shares the request's one client.
- 81, the host in the error: I see it as you ruled.
- 65, the host's answer down to a sub app: nothing more in it than 20 to a program.

## Seen on the way, not about secrets, runtime2 too

`write out "%a% / %b%"` with two dicts fails: `MaterializeFailed ... Cannot write the start of an object/array after a
single JSON value` (run on both).
