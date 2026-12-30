# v17: plang's id is a number again

Two typed things in the rows `Run`: `data.@this? id`, what the row or the step brings, judged as before; and
`long? snowflake`, plang's, only when there is no other. `statement.Bind` takes both, so nothing asks a value which it is.
`write.Row` gets the value the id has, as it did before v16. Checked by the db tests and by the bytes of `BENCH_DB=list` and
`step`.
