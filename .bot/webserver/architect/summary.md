# webserver: the architect's log

## 2026-12-29: the talk with Ingi begins

The web server module for runtime2. v0.1's was read whole (`origin/main`, `PLang/Modules/WebserverModule/`): what it does over HTTP is worth keeping, how it's built isn't. Nothing is built and no bot is started; there is no plan file yet.

### Replaced decisions

| Was | Now | What changed |
|---|---|---|
| the architect's suggestion: `add route` steps come before `start webserver` | 3 | Ingi: "no, I wouldn't say that": with several servers, nothing says which one a route belongs to |

### Decisions

| # | What | Ingi's words | Whose |
|---|---|---|---|
| 1 | Where each actor's data is stored is the database's, not this branch's. The server runs without it | "Let's not worry about that. That's database problem, not your problem. And server can run with it without it fine." | Ingi |
| 2 | Starting a server is a step about as sketched: `start webserver, port 443, certificate "cert.pem"`. The wording isn't final | "Starting a web server, yeah, that's something like that, like you saw." | Ingi |
| 3 | A server is bound to a host and written to a variable, and a route is added to that server. Several servers can run in one app | "we would bind each web server to a specific host. Then we would write that web server instance into a variable, and we could modify that variable in some way" | Ingi |
| 4 | Routes are added and changed on a running server | "We need to have routes added dynamically … we need to be able to modify it now live in the live web servers" | Ingi |
| 5 | A server never answers before its routes are there: nobody gets a 404 for a page that is about to exist | "there will be a split second when the route doesn't exist … That's not good" | Ingi |

### Leaning, not settled

- **How 5 is met.** The architect first suggested `create webserver`, then the routes, then `start %plang%`, since `%plang%` isn't written while `on start` runs. Ingi: "Why doesn't the plan[g] go into that action?" It can: a goal an option calls is handed a value by name today (`[GoalCallback("chunk")]`, `http/request.cs:47`). So the suggestion is now v0.1's form: `start webserver, …, on start call AddRoutes, write to %plang%`, the goal handed the server as `%webserver%`, run before the port opens. No `create`, no server that is made but not started. The other moments are events, bound in that goal. Adding a route that is there replaces it in one go. Asked 2026-12-29.
- **One event for serving requests**, in place of v0.1's nine `on …` options (Ingi: "we would probably have one event there for serving requests"). Asked, not answered: whether it also runs for a request that is served a file.
- **A request's goal reaches the server it came to** through the request, since `%plang%` is a variable of the app that started the server and a request is an app of its own. Asked 2026-12-29.

### Parked

Two servers on one port, told apart by host. Which files are served; forms that ask the user; the open connection to the page; automatic certificates.
