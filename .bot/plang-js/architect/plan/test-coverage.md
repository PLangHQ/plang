# Test coverage, stage 1

## Behaviour

| Behaviour | Sense |
|---|---|
| each type (text, number, bool, null, dict, list, error) reads what plang wrote and writes what plang reads | green |
| `property` is read and written beside `value` | green |
| `properties` that arrive are skipped | green |
| a `signature` layer reads its Data and holds the signature | green |
| a value is read by its type at the first ask, not before | green |
| a large number written as text keeps every digit | green |
| every Data has a context, and context has app | green |
| the key is made at the first need and is the same after a reload | green |
| Ed25519 is used where the browser has it, P-384 where not | green |
| the private key can't be read out by a script | negative |
| a signature holds over the bytes as written, with non-ASCII and `+ < > & '` | green |

## Failures

| Failure | Expected |
|---|---|
| a type name plang.js has no folder for | an error naming the type, never a guess |
| a layer whose `@schema` is unknown | refused |
| a value row with no `type` (not null) | refused |
| text that isn't the format | an error Data, no exception reaching the page |
| a byte changed after signing | the signature doesn't hold |
| the compiler's hash doesn't match the pinned one | the build fails and doesn't run it |

## New surfaces

`js/plang/`: `app`, `app/actor`, `app/actor/context`, `app/data`, `app/type` and its item folders, the reader and writer, the key and signing; a build step for `tsc`. Names follow `PLang/app`; read the C# before naming a member.
