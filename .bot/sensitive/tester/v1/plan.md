# tester v1 on sensitive: plan

Asked by the architect. Parent: runtime2 d200c5ae4. Head at the start: 6e1cc72dc.

1. **Rows runtime2 saved** (decisions 29, 63). One app folder, two builds (a worktree of d200c5ae4, removed after).
   Identity (same one, signs and verifies), llm key and decider key (made up, seen arriving at a local fake server),
   list and dict with a null (signed, from the store and from a file), the terminal's environment setting and http's
   default headers with a secret. Then: what this branch saves is as before for everything that isn't a secret.
2. **Gate** after the coder's commit for decision 84: `./dev.sh full`, `plang --test` on a fresh build.
3. **Are the tests true?** Mutations on decisions 20, 45, 66, 72, 77; look for a decision with no test.
4. **As a person writes it:** `ask` for a password, then hash, request, save, program, `write out`.

One report: PASS or FAIL on its first line.
