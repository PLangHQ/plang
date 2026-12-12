# Iroh: tell another plang app what to do

The `iroh` module connects plang apps peer to peer by key, not by ip address. It is built on [iroh](https://iroh.computer) (QUIC, hole punching, relay fallback). Every command is signed with the sender's plang identity, and the receiving app decides who may run what.

## Make a key

An endpoint key is the address of this app. It is created once, saved in the app's settings, and is not the same as the identity key that signs commands.

```plang
PrintKey
- get iroh key, write to %key%
- write out "Send commands to %key.EndpointId%"
```

`get iroh key` returns the key and creates it when it is missing; it never fails. `get iroh key 'kiosk'` is a second, named key. `start listening` creates the key the same way and prints ` - Listening on iroh 'default' <endpoint id>`.

`create iroh key` is for making a new key on purpose. When the key exists it fails with `IrohKeyExists` (409); add `replace` to make a new one, which changes the endpoint id peers dial. A key that this app is listening or connected on cannot be replaced: `stop iroh, key 'kiosk'` first. The secret is never returned.

## Listen

```plang
Start
- start listening, on incoming call Allow, write to %listener%

Allow
- if %Identity% != %Settings.TrustedIdentity% then
    - throw error "Not allowed", 403
```

Listening keeps the app running. `on incoming` is required. A command that is not signed, or whose signature is wrong, is declined before your goal is called. The goal gets `%Identity%` (the signer), `%request%` (`%request.goal%`, `%request.parameters%` and `%request.files%`, a list of `{name, size}`), `%EndpointId%` and `%peer%`. When it throws an error the command is declined, otherwise the requested goal runs with `%Identity%` as a parameter and what it returns goes back to the sender.

A sender sets only variables of the call, never a setting or a system variable: a parameter named `Settings.…` or `!…` is
not set (it is still in `%request.parameters%`). A command that sends the same name twice, e.g. `seq` and `SEQ`, is declined.

## Connect and tell

A connection is kept by the runtime under the peer's key (its endpoint id), not by the goal that made it. Any goal can use it: a scheduled run, a request, an event. Tell the peer by its key, and connect when the tell says there is no connection:

```plang
Update
- tell %kioskKey% to Update, version: "1", timeout 30 seconds,
    on error NotConnected call Connect, retry 3 times, wait 10 seconds between retries,
    write to %result%

Connect
- connect to iroh peer %kioskKey%
```

- `tell` waits for the answer (60 seconds by default, `timeout 30 seconds` changes it). `%result%` is what the remote goal returns. A declined command is an error in the step, so `on error` works.
- `tell` to a key with no open connection fails with the error key `NotConnected`. The first tell makes the connection this way, and so does the first tell after a connection was lost.
- There is one connection per key. A `connect` to a key that is already connected returns the open connection, so connecting again does not dial again.
- An open connection keeps the app running, as a webserver does. No `keep alive` is needed. An app that connects once and has nothing else to do ends only when the connection closes, or with `disconnect from %kioskKey%`.
- This holds after an error too: when a step fails, the `disconnect` below it never runs and a command line app stays up instead of ending with exit code 1. Put the work in its own goal and disconnect in its error handler:

  ```plang
  Start
  - connect to iroh peer %kioskKey%
  - call goal Work, on error call Failed
  - disconnect from iroh peer %kioskKey%

  Work
  - tell peer id %kioskKey% to Update, timeout 20 seconds

  Failed
  - disconnect from iroh peer %kioskKey%
  - throw %!error%
  ```
- The wait between retries is `wait 10 seconds between retries`, or `retry 3 times over 30 seconds`, which spreads the tries over that time (10 seconds between them).

### Push: the peer sends to you

The usual pattern: the app subscribes once, and the peer tells it when it has something. The app must take commands on its own connection (`when a command comes in`), and connect and subscribe again when the connection closes, since no later step would notice.

```plang
Start
- call goal Subscribe

Subscribe
- tell %agentEndpoint% to Subscribe, since: %lastSeq%, timeout 10 seconds,
    on error NotConnected call Connect, retry 100 times, wait 10 seconds between retries

Connect
- connect to iroh peer %agentEndpoint%, when a command comes in run Allow, when the connection closes run Subscribe

Allow
- if %Identity% != %Settings.AgentIdentity% then
    - throw error "Not allowed", 403

Ingest
- write out "got %at%"
```

The peer keeps the subscriber's identity and tells it by that:

```plang
Subscribe
- cache %Identity% for 30 days, key "subscriber"

Push
- get cache "subscriber", write to %subscriber%
- tell peer id %subscriber% to Ingest, at: %Now%, timeout 10 seconds, on error call goal Dropped
```

- A peer that connected to `start listening` is kept under the `%Identity%` that signed its command, once `on incoming` allowed it. `tell %x%` and `tell peer id %x%` both work when `%x%` holds a key or an identity.
- `when the connection closes` runs when the peer or the network ends the connection, not after `disconnect`.
- The connect step can also be written `connect to %agentEndpoint%, on incoming call Allow, on closed call Subscribe`.

### Pull: you ask the peer

When the app asks on a schedule, the connection made by one run is used by the next:

```plang
Start
- every 5 minutes call goal Pull
- start scheduler

Pull
- set %next% = 1
- go through 20 times, call Fetch

Fetch
- tell %agentEndpoint% to Snapshot, seq: %next%, timeout 30 seconds,
    on error NotConnected call Connect, retry 3 times,
    write to %env%
- if %env.next% = "" then
    - call goal NoEnvelope
- set %next% = %env.next%

NoEnvelope
- end goal and 2 levels up

Connect
- connect to iroh peer %agentEndpoint%, on error call goal Unreachable

Unreachable
- end goal and 3 levels up
```

- The loop stops with `end goal`, no flag. `end goal` ends the goal it is in and `N levels up` also ends the N goals that called it. NoEnvelope (0), Fetch (1) and Pull (2) end, so the loop stops. Ending only Fetch would go on with the next item.
- Connect has its own `on error`. Without it, a peer that is not there stops the app. Unreachable ends this pull and the next pull tries again.

### A peer that goes away

A peer that disappears without closing (a crash, a lost network) is noticed after the idle timeout, about 30 seconds.
- A `tell` that is waiting when that happens fails with `NotConnected`, so `on error NotConnected call Connect, retry ...` connects again. A `tell` that only runs past its `timeout` on an open connection fails with a general error.
- `when the connection closes` runs then, so in the push pattern the app subscribes again.

A step can also tell the connection object that `connect ..., write to %agent%` returns: `tell %agent% to X`.

## Send files with the command

`files:` is a path of a file, a path of a folder (all files in it, and the folders under it), or a list of paths. The
files go over the connection as one stream; nothing is cut up in the app.

```plang
SendUpdate
- tell %agent% to Update, files: "/dist", on progress call ShowProgress, timeout 600 seconds, write to %result%
- tell %agent% to Update, files: %package%, timeout 120 seconds, write to %result%

ShowProgress
- write out "%percent%% (%sent% of %total% bytes), file %fileNumber% of %fileCount%: %fileName%"

Update
- write out "Got %request.files%"
- [file] move %request.files[0]% to "/update/package.tgz"
- return "scheduled"
```

(`file:` is the same as `files:` with one path.)

The names, sizes and sha256 of the files are in the signed command. The receiver calls `on incoming` first (it gets
`%request.files%`, the names and sizes) and takes no file bytes until that goal
has passed. Then the files are saved under `/.tmp/iroh/<id>/` in the receiving app, each sha256 is checked, and the goal
runs with `%request.files%`, the saved paths, one for each file (the parameters the sender gave stay as they were sent;
what the runtime adds is under `%request%`, so a sender must not send a parameter named `request`). A folder keeps its
folders under `<id>`: sending `/dist` gives `/.tmp/iroh/<id>/app.dll` and `/.tmp/iroh/<id>/lib/x.dll`; files given by a
list are saved by their file names, which must differ. A file that does not match declines the command. After a
successful command the files belong to the goal, so move or delete them. Folders older than a day are removed when the
app starts listening. At most 10000 files, and the sum of the sizes at most 512 MB, change it with the setting
`IrohMaxFileBytes`.

`on progress call X` runs X about every second while the files are sent (the parameter `progressEveryInSeconds` changes
it) and once more when all is sent. It gets `%sent%` and `%total%` in bytes, `%percent%`,
`%fileName%` (the file being sent), `%fileNumber%` and `%fileCount%`. The progress goal runs on the sending side only.
If it fails, the files are still sent and the error comes after the peer has answered.

The receiving app needs a goal to run, the one named in the command. Moving a saved file out of the app's folder needs
access like any other file step. A goal that runs for a command from a peer cannot ask for it (no one is there to
answer): the step fails at once with the error key `FileAccessNotGranted` (403), which the sender gets back, and the file
stays in `/.tmp/iroh`. Give the agent access to the destination before `start listening`, in its Start goal. On Windows
write the drive letter: `- give access to "C:/kiosk"` (`//` is the root of the app's own drive, so `"//kiosk"` is
`C:\kiosk` there; `"//C:/kiosk"` is not a path). The same holds for the goals of a named pipe and of stdio
([NamedPipe.md](NamedPipe.md), [Process.md](Process.md)).

## Write out to a peer, and ask it

An app can write out to a peer and ask it a question, the way it writes to and asks a user. The peer decides what to
do with them, with `on output` and `on ask` on its `start listening` (or `connect`):

```plang
/ the app that asks, e.g. a bot runner
Start
- connect to %robbiKey%, on incoming call Allow, write to %robbi%
- write out "starting the job" to %robbi%
- ask user "Allow Claude to run git push?" to %robbi%, keep %task%, write to %answer%
- write out "the answer was %answer% for %task%"

/ the peer that answers, e.g. Robbi
Start
- start listening, on incoming call Allow, on output call ShowOutput, on ask call AskIngi

ShowOutput
/ %message% is what the peer wrote out, %peer% the peer
- append "%message%\n" to file "/robbi.log"

AskIngi
/ %question%, %callback% and %peer%
- ask user %question%, write to %answer%
- answer %callback% with %answer%
```

- `write out %x% to %peer%` goes to the peer's `on output` goal as `%message%`. It waits until that goal has run.
- `ask user "..." to %peer%` sends the question and **the goal stops there**, the same as an ask in a web request. When
  the peer answers (`answer %callback% with %answer%`, from any goal, at any time), the goal that asked runs again
  **from the ask step**, with the answer in its variable. Variables it needs after the answer are kept with
  `keep %x%` (callbackData); others are not there any more. The callback is signed by the asking app and checked
  when the answer comes back.
- The asking app takes the answer as a command from the peer, so it needs `on incoming` on its connect (the peer is
  checked there like any command).
- A peer without `on output` / `on ask` declines with 404.
- The goal that asked runs from the ask step on: a goal that called it does not go on.

## Wire format

One bidirectional QUIC stream per `tell`, ALPN `plang/tell/1`. The request is a 4 byte big endian header length, the header, then the bytes of the files one after the other when there are files. The header is JSON `{ "Signature": <signed message>, "Payload": <string> }` where the payload is `{ goal, parameters, created, to, file: { name, size, sha256 } }` for one file without a folder (as older runtimes read it) or `{ ..., files: [ { name, size, sha256 }, ... ] }` otherwise (`name` is a relative path with `/`), and the signature covers the payload text. `to` is the receiver's endpoint id and is checked when the sender connected by id. The files go in 64 KB chunks, each with a 30 second timeout. The answer is `{ Ok, Result, Error, StatusCode }`. The stream is closed after the answer.

## Limits to know

- The C interface gives no peer endpoint id on an accepted connection, so the receiver authenticates the sender by the plang signature alone.
- A peer that disappears without closing is only noticed after the QUIC idle timeout (see [A peer that goes away](#a-peer-that-goes-away)).
- A command without an identity is declined and its connection closed. A new connection from the same identity replaces the old one.
- The signing service refuses a signature older than its expiry and a nonce it has seen, so a replayed command is declined. How long nonces are kept across a restart is not verified.
- A file that is cut off halfway is not resumed, send it again. A 40 MB file took 2 seconds between two processes on one machine, direct, so the speed over a relay is not measured.
- **On Windows, allow plang.exe in the firewall or every transfer goes through a relay.** On a network that Windows calls
  Public, the firewall drops the UDP that peers send to the app unasked, so no direct connection is made and the data
  takes the relay: 152 MB took 16 minutes and was not done, about 145 KB/s. With an inbound rule for plang.exe it took
  14 seconds, about 10 MB/s, between two machines on one LAN. In PowerShell as administrator:
  `New-NetFirewallRule -DisplayName "plang iroh" -Direction Inbound -Protocol UDP -Program "C:\path\to\plang.exe" -RemoteAddress LocalSubnet -Profile Any -Action Allow`.
  `LocalSubnet` lets only the local network in; the app listens on a random UDP port unless `port` is given.
- The free n0 relays are for development. Make the relay configurable before relying on it in production.
