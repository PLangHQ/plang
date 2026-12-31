Name — the data source's name, parts with a slash between them · say: `create data source users/%user.id%`, `create data source shop` · builder: the step's own word or words, as text; a variable in it stays as written.
Setup — the goal that makes its tables · say: `setup goal UserTables` · builder: the goal's name; left out when the step names none.
Path — the file the database is in · say: `path data/old.sqlite` · builder: ONLY when the step says a file.
Kind — the kind of database · builder: leave it out; only when the step names one.
