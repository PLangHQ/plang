# error-type-name: baseline (v1)

The task limits test runs to the touched classes and the ones beside them, so there is no full baseline.
Before the production change, with the two new tests in place:

| Class | Total | Failed |
|---|---|---|
| PrLoadTests | 15 | 1: APrThatReadsAsAText_IsRefused_NamingItsPlangType (new) |
| DefaultEvaluatorTests | 72 | 1: AComparisonThatOverflows_NamesEachSidesPlangType (new) |
