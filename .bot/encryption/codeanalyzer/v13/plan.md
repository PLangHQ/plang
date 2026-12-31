# v13: decision 60 as built (23cc8140c..cbfb44c10)

Asked by the architect. The rule: `%x!note%` is about a value and stays in the app, neither signed nor sent.

TRY, by a run:
1. a write through a `!` path that changes what a signed value holds, with the signature staying
2. a `!` note on something inside a run that is inside a signed value
3. an outside `properties` field read anywhere but the store, a run, an own-key value

Then: mutations on the changed lines, the request bench A B A B, the five passes on the touched files.
Not in scope: the `Data.Encrypt` fix (decision 64) that comes on top.
