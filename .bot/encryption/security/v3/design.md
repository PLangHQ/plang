# security v3: encryption, the plan's rules 1 to 21 (read only, plan at 8a8d40630 on `birth-cost`)

Read the whole plan again: "What the developer sees", "The shape", "What must hold" 1 to 21, "Security", stages, tests. Nothing run, nothing built.

**Verdict: PASS.** No critical or high open. E1 is in (rule 8 and the two parts of a named key, with the HKDF "what it is for" line that stops a friend's value claiming to be the app's own: a value that says "own part" must open under the own key, which only the app has). E2 is in (rules 3, 4, 9). The rest below are conditions and wording, none a reason to wait.

## On rule 3 (the architect's change to E2)

Agreed, and it is better than mine. An id is the key holder's own word: Bob hands me his public half under Carol's id, I sign "for Carol's id", he opens and re-closes it for Carol, and it holds. A **hash of the whole public half I closed with** (all 1216 bytes of the X-Wing key, so a key that borrows Carol's X25519 part and brings its own ML-KEM part hashes differently) can't be claimed by anyone: Bob may give me Carol's key (then he can't open what I close) or his own (then the signature says "Bob"). The opener compares the signed hash with the hash of **the public half of the pair that actually opened it**, not with anything the value says (rule 9). Same reason as 14: an id would have been a name from outside.

## Left, each a line

1. **Rule 3 and the shape section disagree in words.** "The shape", the paragraph "What is closed" (line 80), says "with the friend's public half in what is signed"; rule 3 says its hash. Write the hash in both, and keep it inside what the signature hashes (a property of the value, or a contract string), never a new field of `ToSigningBytes` (locked).
2. **E3 stays Ingi's, and it blocks stage 3, not stage 1 or 2.** A signed key is Eve's own signed by herself; the step must state the signer (`for %key% from %friend%`) or the docs must say how the first key is checked. Stage 3 doesn't start before he answers.
3. **A password's value is not necessarily signed.** Rule 8 says a password's value is read "as anything that arrives": signature checked, nonce once. For one the app made for itself, with no signature, that reads as "unsigned from outside": say that it is accepted as from outside (no signature needed, nothing in it trusted), and that **only** a friend's value must be signed (rule 9).
4. **A limit on passwords in flight.** Rule 88 caps the cost a value may ask (1 GiB, 10 passes), good; add the other half of my E4: a semaphore on Argon2 runs at once, so a hundred requests at 64 MiB aren't 6.4 GB.
5. **A valid `.enc` swapped for another valid `.enc`.** An own-part value is bound to its key and its version, not to a place, so an attacker who can write the app's files can put an older genuine value where a newer was. AEAD can't help. Write it in the docs as a limit (the app's files are the app's; a place or a counter bound in is a later choice). Low.
6. **A sub app has its own keys, never its maker's** (as the db plan decided for data sources, 69). The setting is the System's of each app, so by the plan's own shape it holds; say it in a test: a sub app's `encrypt` makes its own default key, and its maker's file doesn't open in it.
7. **Rule 20's "always signs" and a channel to a friend:** the signature is the app's identity, so rule 9 and the channel's replay check hold; its nonce store must keep the entry until the signature's end, as for an Out arrival (`signature/this.cs:129-132`). A channel that outlives a restart: the cache is the app's; say so (a replay after a restart inside the window passes today's cache, in-memory or not). Low, and it is the signing layer's, not this branch's.

## Checked again against my v1/v2

E1 yes (8, the table, 1). E2 yes (3, 4, 9, 80). E4 yes (88; item 4). E5 yes (1). E6 yes (89). E7, lock: 13, 14. E8: 6. E9: 12. E10, E11: 10. D1: line 65. D2: 19. D3: 20. D4: 20. D5: 21. D6: tests list, add "a write's result and the debug line hold nothing of the plain" to the channel's tests (stage 5). N1: 17. N2: 18. N3 to N6 in the backlog: fine, none is on this branch's path.
