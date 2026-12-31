# webserver, coder

**Version:** v16, stage 6: on the internet, after the codeanalyzer's first round. Details in `v15/result.md` and `v16/result.md`; files (stage 4) are v11 to v14, incoming and the answer v3 to v10.

**What this is.** Plang answers on the web. Until now a server was safe only on the developer's own machine. Now it can stand on the internet: it answers https, sends plain http and `www.` to its one address, and answers nobody who asks for another name.

```plang
Start
- start webserver, host plang.is, port 443, certificate "/cert/chain.pem", key "/cert/key.pem", on start call Configure

Configure
- set %!webserver.setting.proxy% = "10.0.0.1"
- set %!webserver.setting.origin% = "https://app.plang.is"
- add route "/order", POST, no signature, call Order
```

**How it is built** (`PLang/app/module/webserver/`):

- `type/certificate`: says itself whether it changed and whether it can be used. A renewed one is taken within about a second, with no restart. Its key is never sent, told or kept as text.
- `type/host`: what the name a visitor asked by is to the server: the same, its `www.`, or another's (421).
- `type/http`: `%server.http%`, where it answers plain http. The provider's listener is behind it, never seen by a program.
- `type/address`: reads an address as somebody writes it, for `proxy` and `ip` both.
- `type/proxy`, `type/ip`: whose word is taken for who asks. Nobody's until the app names one.
- `type/origin`, `type/request/origin`: which website's page sent a request. Another's may read nothing and post nothing (403), unless the app names it.
- `type/connection`: one count of what is open, for both ports.
- `type/answer`: `Header` is what every head says.
- `setting/`: `http.port`, `connection.concurrent`, `proxy`, `origin`. A value one can't take fails the step that sets it.
- `code/Kestrel.cs` is still the only file that knows ASP.NET.

The order a request is judged in is `Respond` in `type/request/this.cs`. Nothing of the app's runs before a name, a path and a route have been found:

```csharp
// a proxy the app named may ask by any name
var name = IsProxied ? host.Fit.same : Webserver.Name.Of(Message.Host);
if (name == host.Fit.other) { await End(421); return; }
```

**What the codeanalyzer flagged (v14), and what changed:** `write out %server%` failed on every server with a plain port, since `%server.http%` was the provider's own object. Now it is a plang value:

```csharp
public listener.@this? Http { get; private set; }   // before: 'Kestrel+Listener' has no wire contract
public http.@this? Http { get; private set; }       // now: {"port": 80}
```

A server at `::1` behind a proxy takes its own pages' posts, and a proxy written `::ffff:127.0.0.1` is believed. The four small findings are fixed too.

**Done first:** runtime2 merged in (`460e1f79a`), and what stage 4 left (`7e378773d`: an ended answer is never cut off, one whose end stands still is let go).

**Say it out loud:** three of row 89's cases (no `Host`, two, a broken one) are a 400 from Kestrel over HTTP/1.1, not a 421. Nothing runs and nothing is sent, and our own server says 421 to all seven. Kestrel has no way to let them through.

**What to know before going on:**

- `host 0.0.0.0` takes any name, and opens no plain port.
- An https server on `localhost` says HSTS too, so a browser then wants https from all of localhost for 30 days. The architect's to say.
- A copy or a hard link of the server's key under another name is sent like any file.
- The private `Apply` of settings (locked core, behaviour only) lets an option's setter refuse a value.
- Nothing is run on Windows or macOS.

**The gate:** `./dev.sh full` on `5c23a0868`; what follows it is only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 9562 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1479, 726, 1024, 207, 1671 | 0 |
| plang --test | 690 | 0 (689 pass, 1 skipped, 0 stale) |

**What's left:**

- The codeanalyzer's second round, then security, with F14.
- F15 and F20 wait for Ingi. The birth bytes of stage 6 are in the backlog. This isn't merged into runtime2.
