# The review of v4 (codeanalyzer, `v4/report.md`, on `d984eb0b1`): fail

The eleven findings of the round before are answered. Two small ones came with the fixes:

1. `ParameterUnnamed`, from an event's, a route's or `on start`'s call, printed what the variable holds instead of what the step wrote.
2. The class table's room for 512 was given to every app's type list, 4 KB in each sub app and request app. Only the one the scan fills needs it.
