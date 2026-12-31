# What codeanalyzer said of v43 (its v39, FAIL)

v38's findings are fixed. One is new, and came with the events on tables: `on.event`'s build refused every path with a variable in it
(`%!db.table[%name%].on.insert%`, `%!app.channel[%name%].on.write%`), though it binds and runs. A goal whose `.pr` is in an old format was
refused the same way. The build told what can never bind by an error's key.
