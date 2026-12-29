# webserver: the architect's log

## 2026-12-29: the talk with Ingi begins

The web server module for runtime2. v0.1's was read whole (`origin/main`, `PLang/Modules/WebserverModule/`): what it does over HTTP is worth keeping, how it's built isn't. Nothing is built and no bot is started; there is no plan file yet.

### Decisions

| # | What | Ingi's words | Whose |
|---|---|---|---|
| 1 | Where each actor's data is stored is the database's, not this branch's. The server runs without it | "Let's not worry about that. That's database problem, not your problem. And server can run with it without it fine." | Ingi |
| 2 | Starting a server reads about as sketched: the routes, then `start webserver, port 443, certificate "cert.pem"`. The wording isn't final | "Starting a web server, yeah, that's something like that, like you saw." | Ingi |

### Leaning, not settled

- **One event for serving requests**, in place of v0.1's nine `on …` options (Ingi: "we would probably have one event there for serving requests"). Asked: whether it also runs for a request that is served a file.

### Parked

Which files are served; forms that ask the user; the open connection to the page; automatic certificates.
