# tester v5 (coder v5): the tests of rounds 4 and 5

Production code is unchanged since 28c9a0c59 (v3's judged commit); the new commits add tests.
- Read each new body against its comment.
- Run the four changed classes. The full run is the coder's (f48bd6aa9), not repeated.
- Mutate: each v3 finding put back, plus what the coder did not see red (foreign keys, attach limit, the success rows,
  AListOfRows_Joins), plus a few breaks nobody has tried.
