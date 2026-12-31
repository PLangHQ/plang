# builder v8: webserver stage 7, result

No teaching changed, so no pin was re-run. No question for the architect.

## The four sentences, three builds each, no cache

| sentence | built as | right |
|---|---|---|
| `set %!webserver.setting.request.concurrent% = 100` | `variable.set(Name="%!webserver.setting.request.concurrent%", Value=100)` | 3 of 3 |
| `set %p95% = %!webserver.metric.hour.p95%` | `variable.set(Name="%p95%", Value="%!webserver.metric.hour.p95%")` | 3 of 3 |
| `set %count% = %!webserver.route["/product/%id%"].metric.day.count%` | `variable.set(Name="%count%", Value=…)` | 3 of 3 |
| `write out %server.metric.hour%` | `output.write(Data="%server.metric.hour%")` | 3 of 3 |

- Third sentence: in the `.pr` the `%id%` is part of the index's text (`{"index":{"text":"/product/%id%"}}`), not a
  variable of the step's.
- Fourth: in one of the builds the writer was asked once more (it had left `%server.metric.hour%` out), then built
  it right. Once, so no sentence was added.

## The third sentence at run time

A throwaway server with routes `/product/%id%` and `/status`; the `/status` goal did `set %id% = "other"` first.
After one request to a product it read `count 1` and a p95 of 43.97 ms: the step's own `%id%` does not reach into
the route's name. `%server.metric.hour%` printed
`{"count":2,"error":0,"p50":14.89,"p90":43.969,"p95":43.969,"p99":43.969,"max":43.969}`.
(Times from this container's machine.)

## The three tests

`metric/CountsAndTimes`, `setting/Concurrent`, `setting/APageSeesIt`: built on the first pass, no step refused.
In `Concurrent` the decider was unsure of `on.error` on the `delete file … ignore if not found` step (0.72); it
built as `on.error(Key="NotFound", Ignore=true)`, which is right.

`plan/webserver`: 46 total, 46 pass, 0 stale, three runs of three (`Concurrent` hangs on timing).

The keys went as `CLAUDE.md` describes: the first command ended `MissingLlmKey`, the second saved.
