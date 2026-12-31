# v10: what was done

`Read` (`type/request/this.Data.cs`) always answers now:

- a charset .NET won't read (utf-7) is the visitor's 400, as other bodies that don't read;
- any other exception is the app's own trouble: a 500 with its number, on the `error` channel.

So the read that `Close` waits for never faults, `End` doesn't throw, and what runs after the request runs. No new name and no new member.

## Tests (`IncomingTests`)

- `ABodyThatDoesntRead_IsTold_AndWhatRunsAfterRuns`: ten bodies, with `after request` bound. Only utf-7 was red: a lone surrogate, broken json, a form with bad escapes and a multipart with no boundary, no end or no name were right already. The `@schema` body is one of the ten.
- `ABodyThatBreaksInAnotherWay_IsA500_AndWhatRunsAfterRuns`: a body stream that throws an exception nobody listed.

Mutations, each reverted: without the `AppException` arm the `@schema` case is red; without the last catch the second test is; without the cause in `list` the `@schema` case is.

`ServerFixture`'s `Message` and `Asked` can be given a body.

## Smells checked

*Fork*, *second answer*, *late stamp*, *no static*: none new.

The codeanalyzer's `1e999999` is in the backlog.
