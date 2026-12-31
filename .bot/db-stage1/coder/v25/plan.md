# v25: what codeanalyzer v24 found

Tests first, for 1, 2 and each guard of 3.

1. **One connection for each file database that runs no statement** and is only asked whether the file has moved. It belongs to the
   medium (the file), which opens it first and closes it with the last of the pool. The question is asked after each open too, before anything
   is read: moved, and the new connection is closed. What it costs is measured.
2. **That a database's file was there is kept when it is closed,** by the provider, for the program's own.
3. A test for each guard, red without it; a guard that can't be made red goes.
4. Static lambdas that are handed what they need.
5. The names and the braces.
