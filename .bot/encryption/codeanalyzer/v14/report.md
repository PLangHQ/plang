# v14: encryption, decision 64 and follow-ups (cbfb44c10..3f7af5bb1): PASS

## TRY
- **Saved with the app's own key and not opening again: not found.** Opened after a next run: lists of decimals, big numbers, duration, datetime and guid, nulls, empties, a row-shaped dict, `%a%` in text, unicode, path, identity, an added member, a signed value inside a list, a closed value inside a list, a run, a secret alone and in a dict or list.
- **Refused that would have opened: not found.** What is refused below never opened before either.

## Found beside it: a signed plain number (not from these commits)
A number that carries another app's signature directly (`5`, `1.5`, `0.1`, `-1`, `5.0`; an honest plang sender):
- now: `encrypt` and `file.save(..., Encryption=…)` answer `SignedFormNotKept`, for the app's own key, a friend's and a password;
- at cbfb44c10: they said yes, and it could never be decrypted (`DecryptFailed`, the app and the friend);
- at both: once a step has read it, saving it to a plain `.plang` file succeeds, and the next run's read is `DataHashMismatch`. The file is lost.

Inside a list or a dict it saves and opens. Unused, a plain `.plang` file reads back. `signing.verify` in the run stays ok.

So decision 64's check is right to stop it, but its message is wrong here: the sender wrote it the way plang writes it. The cause is not pinned down: the data record's type reads the same in what was sent and in what was saved (`{"name":"number"}`), while the value has a kind (`long`, `double`) once read. To fix, on `encryption`, before it goes further.

## Also seen
An action value from another app can't be saved, encrypted or not (`MaterializeFailed: failed to read %Value% as action/keep`). Not checked on an earlier commit.

## Follow-up commits
- `View.Keeps`: the five comparisons are one member; `View.Properties` no longer virtual. Same behaviour.
- `IsAbout` without the `parent` condition. Nothing lands below a run today, so nothing goes stale. It adds to the backlog note: if the silent nested `!` write is fixed, a write below a signed run must be looked at too, not only one between.
- The action reader's test holds its guard.

## Mutations (reverted)
| mutated | red |
|---|---|
| no `SignedFormNotKept` check | 7 |
| the store's `Signed` back to the default | 4 |
| action reader reads `properties` everywhere | 1, the new test |

No bench: decision 64 records its cost (10,000 signed rows, 126 → 236 MB). Not re-measured.
The full run is the coder's (C# green but the root red).
