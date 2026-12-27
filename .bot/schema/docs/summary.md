# docs on `schema`

**Version:** v1. **Not finished:** point 16 of the plan waits for the coder's commit.

**What this is:** a schema file is a plang type, and a field that isn't there stops the step.

**What was done:** the new page `Documentation/v0.2/schema.md`, the older pages made untrue, both CLAUDE.md proposals. See `v1/result.md`.

**Code example**

    set %form% = %request% as createUser.schema.json
    write out %form.phnoe%     → stops: a createUser has no phnoe
