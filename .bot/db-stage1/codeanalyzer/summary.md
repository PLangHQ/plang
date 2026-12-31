# db-stage1: codeanalyzer summary

**Version:** v40 (coder v44, builder v21). **Status: FAIL → coder.** Code `a5b5755430`. Report: `v40/report.md`.

## What this is

Events on the tables and columns of a program's database: a goal runs before or after an insert, update, delete or
select, handed the rows.

## What was done

v39's finding is fixed. Open, for the coder: `Cover` (`goal/step/this.Validate.cs:57-80`) does not see a variable inside
an event's path, so `after insert into items in data source users/%user.id%` and `after insert into %name%` are refused
at build. The builder needs no change. The db bench holds (select one is 39.0 us; v39's 45.5 was load).

## Code example

```
%!db.table[%name%]              hop.Inside = %name%
%!db.source["users/%user.id%"]  hop.Inside = empty: a text key, so ask the parser about its text
```

## For v2+ after review

v39 asked for a path with a variable to build. v44 does it for `on.event`'s own walk; its tests' words did not hold the
variable, so `Cover` was never asked.
