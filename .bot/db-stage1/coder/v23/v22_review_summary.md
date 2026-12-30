# What the reviews of v22 said

**security v11: fails, one high.**
- **10, high:** a cached step on `users/%user.id%` gives user 6 what user 5's rows answered. The key of a kept answer
  (`action.Fingerprint`) doesn't know the data source.
- **11, medium:** a user's folder deleted while the program runs. The next write says it went well and is lost, the next read
  gives the deleted rows. Security says it is the architect's (Ingi's) call.
- **12, low:** a read for a value nobody has written for runs the whole setup goal each time. In the backlog.
- **13, low, by reading:** the 256 MB room is looked at between rows, so one row can be bigger.

**codeanalyzer v22: passes, two small.**
- An event's catch took every error, also those of a data source that isn't known.
- A retry whose name can't be told leaves the first try's data source on the frames.
