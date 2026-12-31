# What codeanalyzer (v20) said of v20

Fail. Blocking:

1. A goal that an event runs could write in another user's database: the name in the step was read again, with what its variable
   held by then.
2. `Setup` failed from the second start on when a step named its data source by a variable that an earlier step of `Setup` sets.
3. A step on `data` cost some 3 us more than in run 6.

In the same round: which data source a step says was read in two places (4). Not blocking: a name said in the step was built
again at each step (5). For the architect: a data source can't be widened or removed (6). And six small ones.
