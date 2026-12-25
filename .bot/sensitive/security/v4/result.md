# sensitive — security v4: what moved in 80fba9e53 (105, 106)

**PASS.** Run with made-up secrets against local loggers and local programs.

| What | Run | Result |
|---|---|---|
| `archive.pack`: named, inside a dict, a built text, a literal, a list, a received unread message | yes | all stop; no archive file written (a zip of a non-folder is refused first; the gzip rows are the secret ones) |
| link to a sub app, the call's arguments: the same six | yes | all stop; the program got none of it (only `terminal.send(%pw%)`, named, which goes) |
| http body: json, text, form, plang | yes | named goes; `%form%` and the unread message stop, naming the field |
| 307 to another origin with a named secret in the body | yes | stopped; the other origin got nothing. Same origin: followed |
| a program's pipe (`Channel=%c.pipe%`) | yes | `ChannelNotFound`; no action takes a channel value, so no way found. pipe file empty |
| a window's page (post, call) | **by reading** | both write in `View.Use`, the view the archive rows ran; no browser here |
| sub app → its parent (call and reply) | **by reading** | the same `parent.Json` door in `View.Use`; only PlangOS links that way |

Wording, not security: a named secret at the link or an archive answers "this step would use it as ****: a secret
answers only whether it is empty and whether it is equal", not 106's sentence.
