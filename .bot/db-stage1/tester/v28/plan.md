# tester v28
1. Build, run the db tests. The coder's gate on aaa1df022 stands (only .bot after it): no second full run.
2. Break the two lines v27 found unheld, and see the new tests red.
3. End point 1: break each part of it (ask before a write, before a save, journal, `data` remembered, no file made), since v27 broke it once.
