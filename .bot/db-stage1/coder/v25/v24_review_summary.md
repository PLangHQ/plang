# What was said of v24

**codeanalyzer v24: FAIL.**
- **1, major:** a file replaced while a statement runs. The one connection that could be asked was in use, so the new file was
  opened beside the old journal: a write was lost, and a read got the old rows. I had written this gap down as narrow, by reading.
- **2, major, narrow:** `data` deleted after it was closed, with only Setup on it before: `DataSourceUnfit` and an empty file
  where `DatabaseMissing` was decided.
- **3:** four guards that no test needs.
- **4:** every db step 0.2 KB heavier, by closures.
- **5:** names (`Closed()` closes; `_made` beside `Made()`), and braces in `Lay`.
- **To the architect:** `cp backup.sqlite data.sqlite` isn't seen. Run by codeanalyzer, whose advice is to leave the code and say it in
  the docs.
