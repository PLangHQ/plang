# builder v13
1. Build the new binary, rebuild `columnschange`'s Setup with cache=skip: `drop` writes no `table`.
2. An ordinary build of the db folders, to see that no other saved step is judged differently. `plang --test`.
