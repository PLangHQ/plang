# coder v3: plang-js, the auditor's finding

Pattern: one question, one answer (12): every number kind answers "is this text a number" alike.

1. A test through the type's door (`type.Create(text)`), `int`, `long` and `decimal` with white space; red for `long`.
2. `long`'s text read takes `NumberStyles.Integer`: white space and sign.

Nothing else: the auditor's scope is this finding.
