# What was said of v26

**codeanalyzer v26: FAIL, one test.** The production code passes. `ANameThatBecameALink_IsNotMadeWhereItLeads` stays green without the
look in `Make`: its link leads out of the app, so the gate refuses before the look is reached. I had written that no test can hold that
line. codeanalyzer found one: a link to a name inside the app, which the gate has nothing against.
