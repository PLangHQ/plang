# v9: what was done

## 1. A failed step under an event that returns

```csharp
if (answer.Returned && !result.Success) await context.Actor!.Channel.Report(result);
if (!answer.Success || answer.Returned) result = answer;
```

The error goes to the `error` channel before the return takes its place. The visitor is still sent on, or gets the empty 200 of a goal that was returned out of. A step with `on error ignore` has no error left, so nothing is told.

It is every app's, not only a web server's: an event after a step has no other way to replace a failure with a success.

**Told twice, in one case:** a goal run `after request` that returns two levels up, on a request that failed. The request has told its error already, and `after` tells it again. By reading; I left it, since the alternative is to hold the error back until what runs after the request has ended.

## 2. A refusal is born one

`type/request/Refusal.cs`, internal, is the error of anything a visitor sent that can't be taken: too many fields, `@schema`, too large (413), packed in an unknown way (415), or not what it says it is. `Code` asks `error is Refusal`. Nothing is compared by reference any more, and both `_refused` fields, `path.Refused` and the `Interlocked` are gone.

One thing more is said on the channel: what doesn't read as what it says it is now has its cause in `list` (the json reader's own line). The visitor still gets only the number.

## The bytes

As in v8: birth 2096 KB, a root's request 3238 KB, measured the short way (200 requests).

## New names

`webserver.request.Refusal`. No member on the locked core.

## Smells checked

- *second answer*: two fields and a property that answered "is this the visitor's?" are one class.
- *flat copy*, *no static*, *fork*: none new.
- *broken seal*: none; `after` hands the failed result to the channel whole.
