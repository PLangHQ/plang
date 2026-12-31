# webserver, builder v7: stage 6, on the internet

## Built
`webserver/setting/{Origin, Proxy}` and `webserver/start/{OneAddress, SafetyHeaders}`, all right on the first
pass, built in a throwaway app at the same paths and copied unedited.

## Measured, live, three times each: all 3 of 3

| Step | Built as |
|---|---|
| `start webserver, host plang.is, port 443, certificate "…", key "…", on start call Configure, write to %plang%` | `webserver.start(Host, Port=443, Certificate, Key, OnStart)`; `variable.set(%plang%)` |
| `set %!webserver.setting.proxy% = "10.0.0.1"` and `= ["10.0.0.1", "10.0.0.0/8"]` | `variable.set`, the text and the list |
| `set %!webserver.setting.origin% = "https://app.plang.is"` | `variable.set` |
| `set %!webserver.setting.http.port% = 8080` | `variable.set`, `Value=8080` |

The database module, merged in from runtime2, didn't draw any of these `set` steps.

## The plan's tests: 43 of 43, 0 stale

No teaching or C# changed. No `./dev.sh full`: the coder's gate on `5236b924c` stands.
