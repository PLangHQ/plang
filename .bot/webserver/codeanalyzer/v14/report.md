# codeanalyzer v14: webserver stage 6, on the internet

Judged 54298e8e90 (code: 5236b924c). **Verdict: FAIL, on finding 1. Next: coder.** Nothing for the builder (v7 read;
the plan's tests run 43 of 43, 0 stale).

## Findings, by pattern

### 1. A value always writes itself: `%server%` can't be written once it has a plain port (blocking)

`type/webserver/this.cs:70`, `public listener.@this? Http { get; private set; }`, tagged `[Out]`. A listener is no plang
value: it is the provider's own object (`Kestrel+Listener`), and the golden has `%server.http%` as `clr`.

Run (probe, deleted), with `http.port` set:

| Step | Answer |
|---|---|
| save `%server%` to a `.json` or `.plang` file | `'app.module.webserver.code.Kestrel+Listener' has no wire contract` |
| `output.write` `%server%` | the same |
| save `%server.http%` | the same |

With no plain port all of them work. **A server on port 443 opens 80 by itself (decision 120), so every ordinary
production server has one**, and `write out %server%` fails there and nowhere else. `AProgramReadsThePlainPort` asks only
`%server.http.port%`.

- Why: `[Out]` is on the abstract `listener.Port`; `Kestrel.cs:35` overrides it and the override carries no tag.
- Checked (announced mutation, reverted): `[Out]` on that override gives `"http": {"port": N}`.
- That line alone leaves it to every code provider to remember. The OBP form is a `%server.http%` that is a plang value
  of the module's own, so no provider can break it. If it becomes a registered type, it costs birth bytes (see Bench).
- The test: write `%server%` (json and plang) on a server with both ports.

### 2. The value answers: a server at an IPv6 address behind a proxy refuses its own pages

`type/request/origin/this.cs:31`, `Read($"https://{request.Webserver.Name}")`. `host.Text` has no brackets, so
`https://::1` reads as no website. Run: host `::1`, a named proxy that asks with another `Host`, POST with
`Origin: https://[::1]` → **403**; the same with `plang.test` → 200. Decision 129 says it is the server's own. The name
should say itself as an address writes it (`webserver.Address` already brackets it through `UriBuilder`).

### 3. One concept, one birth method: a written address is read two ways

`type/proxy/this.cs:49-54` reads an address one way, `type/ip/this.cs:31-35` another. Both carry the ".NET reads `10` as
an address" guard, and only `ip` turns `::ffff:a.b.c.d` into `a.b.c.d`. So `set %!webserver.setting.proxy% =
"::ffff:127.0.0.1"` is taken and **the proxy is then never believed** (run; `…/104` too). It fails closed and says
nothing. One member that reads a written address, used by both; or refuse the mapped form at the step.

## Small

4. **The name asked for is read twice.** `message.Host` (the first line's, else `Host`) and `request/origin`'s own
   `Message.Header["Host"]`. No wrong answer today: an absolute-form target is refused as a path before the origin's
   answer matters. Still two answers to one question; the message could keep the asked authority.
5. **`request.IsSecure` is worked out at each ask** (`type/request/this.cs:60`), reading the message again. The brief:
   settled once. It can be settled where `_ip` is.
6. **Creative names** in new code: `certificate._shown`, `._seen`, the record `Now`, `secret` (the key's characters);
   `said` in `origin`; `Refuse(204)` answers an allowed preflight, which refuses nothing.
7. `type/route/static/file._kept` is a new array for each file request, and never changes.

## What the brief asked

- **A name, a proxy, an origin each judged in one place:** yes: `host.Of`, `ip`'s constructor with `proxy.Has`, and
  `request/origin`. The exceptions are 3 and 4.
- **The certificate answers for itself:** yes. It reads, says whether it changed and whether it can be used, and whether a
  file is its key. `webserver` only holds it.
- **Made per connection that could be made once:** nothing. The certificate's context is made once for each certificate;
  Kestrel wants the options object for each handshake. The counting delegate is one per listener.
- **Held memory over https (row 108):** `HeldMemory_DoesntGrowWithTheConnections` passes (2,700 new https connections
  leave under 1.35 MB).

## OBP

- Shape smells: naked collection, middleman, cross-file lock, stored twice (`webserver.Host`/`.Name` are one name as text
  and as `host`; the text is the plang-visible one, left), split lifecycle, flat copy, raw hand-off, stray helper: no
  other hit. Broken seal, opened box, clr leak, late stamp, envelope: none new. Fork, eager placement, verb+noun, glued
  name: none. Second answer: 3, 4. Creative name: 6.
- `certificate.IsKey` compares place strings ignoring case: wider on purpose, it only refuses more.
- Return early, `Async` names, `System.IO`, history in comments: nothing found.
- Locked core: no member added. `type/item/setting.Apply` is a behaviour fix (a setter may refuse). The nine golden lines
  are the module's; `%server.http%` standing there as `clr` is finding 1.
- Stage 4's leftovers (`answer.Cut`, `Give`, the waiting question in `Unlisted`, `index`): closed.

## Bench (planghost, i5-11300H, 8 cpus; `birth request`; load 1.3 to 2.9)

| | v11 (036c9c614) | runtime2 merged (460e1f79a) | stage 6 (54298e8e9) |
|---|---|---|---|
| Sub app birth | 0.06 ms, 35 KB | 0.05 ms, 35 KB | 0.05 ms, 35 KB |
| Root birth | 10.76 ms, 2214 KB | 10.72 ms, 2343 KB | 11.45 ms, **2387 KB** (11.03 ms, 2387 KB again) |
| Sub request | 0.68 ms, 180 KB | 0.68 ms, 180 KB | 0.68 ms, 178 KB |
| Root request | 15.63 ms, 3321 KB | 16.80 ms, 3496 KB | 16.79 ms, **3541 KB** |

- **What a web request pays in apps (sub birth, sub request) hasn't moved.** Times are in the band.
- The merge of runtime2 is +129 KB of root birth and +175 KB of root request: the database module's, not this stage's.
- **Stage 6 is +44 KB of root birth and +45 KB of root request**, over the bands (±25, ±3), once per process. I take it
  to be the new types the app's list takes in (`webserver.proxy`, `webserver.origin`, the two setting classes): inferred
  from the diff, not measured part by part. The branch's decisions don't name the cost; the architect wants a line there
  or a backlog item. Not what fails this.
- A webserver request itself has no bench part.

## Tests run

`./dev.sh build`; Certificate 25, Connection 34, PlainPort 21, ServerName 20, Proxy 18, Origin 26, SafetyHeader 12,
Answer 110, StartStop 22, Spelling 23, NeverSent 36, StaticRoute 8, EveryType 112: no failures.
`plang --test --test.list=plan/webserver`: 43 of 43. No full run (the coder's gate on `5236b924c` stands). Probes and the
mutation are removed.
