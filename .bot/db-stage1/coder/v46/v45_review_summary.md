# What codeanalyzer said of v45 (its v41, FAIL)

v40's finding is fixed, but the fix let wrong answers through, in any step: a variable the answer drops passed when the step also writes it inside a
path. `set %seen[%i%]% = %i%` answered with `Value=true` was saved. And two smaller points: the walk over a variable's hops belongs on the variable, and
`Validate` made a list to hold one error.
