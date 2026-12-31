# encryption stage 1: review plan

Asked by plang-architect. Range: 06dd1c95d..53d2a79ed. Left out: a785a3cac (being taken back) and the five tests the test designer is changing.

1. Read whole: module/setting/named, module/key, crypto/type/encryption/key, crypto/code/ILock and None, crypto/setting, the identity diff, the formal reader's type word. Patterns first, then smells.
2. Does identity behave as before in everything but the sent name? Can two first asks, a failed save or a lock that can't close leave a key half made?
3. Probes for what reading suggests, mutations for what tests might not hold, all reverted.
4. Bench birth and request, parent and branch, A B A B; say who reads the new setting first.
