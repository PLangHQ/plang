# v13: after the coder's b4a392e26 (planghost)
- `setup/columnschange` setup rebuilt (cache=skip): `drop table old_users` has no `table`; `create` and `alter` none;
  its `insert` keeps `{"users": {"insert": ["*"]}}`. No warning, no error.
- An ordinary build of the 49 goals in folders with a db step: no other `.pr` changed.
- `plang --test`: 582, 573 pass, 0 fail, 8 stale (later runs' tests), 1 skipped.
- `create index` isn't in any goal under `test/`; the coder's C# test holds it, and I didn't run that.
