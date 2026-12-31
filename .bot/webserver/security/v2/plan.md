# webserver security, v2: stage 2, run 1

Written up after the work, not before it.

1. Read the brief, the reports and the run's server code (webserver, route address, origin, settings, goal list).
2. Probe a live server with raw sockets, through a throwaway C# test on `ServerFixture` (removed after): addresses,
   value names, secrets from a page, settings across requests, idle and half-sent connections.
3. Re-judge stage 1's F1 to F12 against what is built.
