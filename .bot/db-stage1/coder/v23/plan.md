# v23: a kept answer is its data source's own

1. Tests first, red: a cached select on `users/%user.id%`, with the data source said in the step, by `set`, by a setting, and in a
   cached `call`. The second user gets their own rows; the first still gets the kept answer.
2. `action.Fingerprint` adds the data source the action is on, name and values. It asks the app's data sources, which already
   answer that for the db actions. Internal, so nothing on the locked core.
3. codeanalyzer's two small ones, each with a test seen red.
4. Security's 13 and what the key still doesn't know go to the backlog. **11 isn't built:** it waits for the architect.
