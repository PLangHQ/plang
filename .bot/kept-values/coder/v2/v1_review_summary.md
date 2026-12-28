# v1 review (codeanalyzer, FAIL on ac79da017)

1. `View.Debug` reads files and fetches urls through `View.Content`, and fails on a file that is gone.
2. `reader/Record.cs` picks `setting` out by its class (fork): the choice belongs on the element.
3. `content.Decode` answers a waiting question with a new `PermissionDenied`, untested; the question is dropped.
4. `bool` and `number` readers' summaries tell history.
5. `number` reader: an assignment inside a ternary's argument.
6. `Record.Nothing` and `View.Make` say one thing in two phrasings.
