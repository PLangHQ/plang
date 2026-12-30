# For the builder: stage 2, run 1

`webserver.start`, `webserver.stop`, `route.add` and `route.remove` now run. `route.static`, `webserver.require` and `response.*` still answer `NotBuiltYet`. No teaching was touched, and no action or option changed.

**New to read in a step**

| Words | Reads |
|---|---|
| `%!user.path%`, `%!user.path.text%`, `%!user.path.url%` | the address a request came to; `url` has the server's own name |
| `%!user.identity%`, `%Identity%` | who asks: empty in this stage |
| `%MyIdentity%` | the app's own |
| `%server.port%`, `%server.host%` | of the server `write to %server%` holds; with `port 0` the port it was given |
| `%!webserver.setting.stop.wait%`, `.request.size%`, `.request.timeout%` | the server's settings, set in its `on start` goal; only `stop.wait` does anything yet |

**The 14 plang tests to build** are named in the brief. In a throwaway app this built right the first time, and ran:

```plang
Start
- start webserver, port 0, on start call Configure, write to %server%
- write out "port %server.port%."

Configure
- add route "/slow", call Slow

Slow
- write out "begun, "
- save "in" to 'in.txt'
- wait 1 second
- write out "done"
```

**What an error answers**

- A thrown error answers with its own status, and `throw "x"` with none is a 400.
- Any other error is a 500, whatever its own status is.
- The visitor gets no text in this run, so the message in `TheVisitorSeesIt` is run 2's.
- An unknown address is a 404, another method a 405, and a POST without `no signature` a 401.

**`%!user%`** is a new shortcut, `os/system/shortcut/user.goal`. `os/` can't be built as an app here (`SettingSignatureInvalid` on `os/.data`), so its `.pr` was built in a throwaway app at the same path and copied over unchanged.
