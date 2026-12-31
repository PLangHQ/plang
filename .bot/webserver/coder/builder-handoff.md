# For the builder: stage 7

No new action and no changed teaching. New are two settings (`request.concurrent`, `request.wait`) and what a server says of itself (`metric`, `route[...]`).

## Build these three tests

- `test/plan/webserver/module/webserver/metric/CountsAndTimes.test.goal`
- `test/plan/webserver/module/webserver/setting/Concurrent.test.goal`
- `test/plan/webserver/module/webserver/setting/APageSeesIt.test.goal`

They are stale until then. None of them has been run: the C# tests cover the same behaviour. In `CountsAndTimes` I wrote `, status 500` on the `throw`, since one that names no status is a 400, which is no error in the numbers.

## Three times each, live

| Step | Should be |
|---|---|
| `set %!webserver.setting.request.concurrent% = 100` | `variable.set(Name=%!webserver.setting.request.concurrent%, Value=100)` |
| `set %p95% = %!webserver.metric.hour.p95%` | `variable.set(Name=%p95%, Value=%!webserver.metric.hour.p95%)` |
| `set %count% = %!webserver.route["/product/%id%"].metric.day.count%` | `variable.set(Name=%count%, Value=%!webserver.route["/product/%id%"].metric.day.count%)` |
| `write out %server.metric.hour%` | `output.write(Data=%server.metric.hour%)` |

In the third, `%id%` is a part of the route's name. The run takes the variable as it stands there, in one piece (`MetricTests.ARouteIsAskedByTheAddressTheStepWrote`), whether the step has an `%id%` of its own or not.

## What to know

- `metric` has `hour` and `day`, each with `count`, `error`, `p50`, `p90`, `p95`, `p99` and `max`. The times are numbers, in milliseconds. When nothing was asked `count` is 0 and the times are empty.
- `route["/order"]` is the GET's when several methods have the address; `route["POST /order"]` names another. An address with no route is missing, as any member is.
- A request is counted just after its answer has left, so a test waits a moment before it reads the number.
- `request.concurrent` takes a whole number from 1; `0` and `1.5` fail the step.
- `%!webserver...%` is for a goal the server runs. The step that started the server has `%server...%`.
