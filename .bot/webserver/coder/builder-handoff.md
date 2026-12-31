# For the builder: stage 6

**v16 has nothing to build:** no action, option, teaching or goal changed. The four tests below are built (builder v7). `%server.http%` is now a value of its own, `webserver.http`, with `port`.

No new action, no new option and no changed teaching. `webserver.start` has had `Host`, `Certificate` and `Key` since stage 2; they work now. What is new to build is four settings.

## Build these four tests

- `test/plan/webserver/module/webserver/setting/Origin.test.goal`
- `test/plan/webserver/module/webserver/setting/Proxy.test.goal`
- `test/plan/webserver/module/webserver/start/OneAddress.test.goal`
- `test/plan/webserver/module/webserver/start/SafetyHeaders.test.goal`

They are stale until then. The certificate and key beside `OneAddress` are made up, for `plang.test`. No run of these four has been made: the C# tests cover the same behaviour.

## Three times each, live

| Step | Should be |
|---|---|
| `start webserver, host plang.is, port 443, certificate "…", key "…", on start call X, write to %plang%` | `webserver.start(Host="plang.is", Port=443, Certificate="…", Key="…", OnStart=goal.call(Name="X")); variable.set(Name=%plang%, Value=%!data%)` |
| `set %!webserver.setting.proxy% = "10.0.0.1"` | `variable.set(Name=%!webserver.setting.proxy%, Value="10.0.0.1")` |
| `set %!webserver.setting.proxy% = ["10.0.0.1", "10.0.0.0/8"]` | the same, `Value=["10.0.0.1", "10.0.0.0/8"]` |
| `set %!webserver.setting.origin% = "https://app.plang.is"` | `variable.set(Name=%!webserver.setting.origin%, Value="https://app.plang.is")` |
| `set %!webserver.setting.http.port% = 8080` | `variable.set(Name=%!webserver.setting.http.port%, Value=8080)` |

`%!webserver.setting.connection.concurrent%` is new too.

## What to know

- A value a setting can't take fails its step: `"abc"` as a proxy, `"*"` or `"app.plang.is"` as an origin, `70000` as the plain port, `0` connections.
- `%server.http.port%` is the plain port that was opened. `%server.http%` is null when there is none, and always with `host 0.0.0.0`.
- An http request a test sends must ask for a name the server answers, or it gets a 421: with no host in the step that is `localhost` or `127.0.0.1`.
