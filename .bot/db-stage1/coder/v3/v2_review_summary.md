# codeanalyzer v2, on 057389878: question

`or` on a `list<dict>` answered `list<dict>`, where a comparison and `and` answer `list`: it couldn't ask `list.Of`, so it
imitated it (clone, add an empty list, `RemoveAt` for each row that goes). Decision 98: `list.Of` is `internal`. The rest passed.
