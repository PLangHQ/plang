# v18: the codeanalyzer's findings on stage 7 (its v16)

On `9ee1a2ad8e`. runtime2 hasn't moved. The baseline is v17's gate on `3f8a09a16`: one C# red, `ATeachingFileThatCantBeRead_…`.

| Finding | Pattern | What is done |
|---|---|---|
| 1, a replaced route is held | the value answers, on the element | `type/route/place`: where a route stands, its address and method, and what was counted there. A route in the place of another stands in that one's place. `_next` and the lock go |
| 2, `["/order"]` gives the POST | one question, one answer | `Get` asks both lists at once: at one method the running one, then the GET |
| 3, a broken read ahead | one door | the body keeps what broke it and tells whoever reads it, after what was read before. It isn't let out of `Refused`: `after request` has to run then (`ABodyThatBreaksInAnotherWay_…`) |
| small | | no last slot; `Now` makes nothing when nothing is old; `Limit` takes the number, and `connection` too; `named` becomes `name.list` |

Tests first, each seen red.
