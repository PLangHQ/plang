# signature-bytes, test-designer v1 (2026-12-31)

**What this is:** `plan/brief-variable.md`: a `variable` from outside is never read. The first piece, tests only.

**Done:** `PLang.Tests/Modules/App/Modules/crypto/EncryptionTests.Variable.cs`, 10 tests.
- Red (5): top of a message, dict entry, list row, a run's body, a `.plang` file somebody else made. Each holds the reader's made-up password today.
- Pins, green (5): in a `property` (the hash refuses the message today), a step's own row, a built row, a `variable` the program makes, our own run holding one, saved and going on.

**Next:** coder changes `type/item/variable/serializer/Reader.cs`. The dict and list tests' last assert (the other entry still reads) runs only once the first passes.
