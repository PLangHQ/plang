# docs on `schema`

**Version:** v1. **Verdict: PASS.** Not merged: the merge waits for Ingi's go.

**What this is:** a schema file is a plang type, and a field that isn't there stops the step.

**What was done:** the new page `Documentation/v0.2/schema.md`, the older pages made untrue, both CLAUDE.md proposals. See `v1/result.md`.

**Code example**

    set %form% = %request% as createUser.schema.json
    write out %form.phnoe%     → stops: a createUser has no phnoe
