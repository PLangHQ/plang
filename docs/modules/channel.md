# Channel Module

A channel is where a program writes and reads: `output`, `error`, `input`, and any you name. `channel.set` backs a channel with a goal, so every write to it runs that goal.

## set

```plang
- set output channel as MyOutput
- set channel "audit" call AuditLog, buffer 65536, timeout 30 seconds
- set system input channel as AskOnPhone
```

Setting a name that exists replaces it.

| Name | Required | Description |
|------|----------|-------------|
| Name | yes | The channel's name |
| Goal | yes | The goal call run for each message |
| Actor | no | Whose channel it is; left out, the actor running the step |
| Buffer | no | Buffer size |
| Timeout | no | How long one message may take |
| Mime, Encoding | no | Content type and text encoding |
| Direction | no | `input`, `output` or `bidirectional`; the names `input` and `output` decide it themselves |

A channel can't encrypt or sign with a key of its own yet. A step that names one fails with `EncryptNotSupported` or `SignNotSupported` (501) and no channel is set: a channel that already stood under the name stays.

## remove

```plang
- remove channel "audit"
```

`output`, `error` and `input` can't be removed; `set` replaces what backs them.
