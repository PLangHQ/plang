Path — the folder to list · say: the folder, inline
Pattern — which files come back, as a glob · say: `matching '<glob>'` · builder: only when the step names one
Recursive — whether sub-folders are searched too · say: `recursive` · builder: true only when the step says to include sub-folders
Returns — a list of `path` values. On what a step wrote it to, `%files!skipped%` is the list of folders a recursive listing didn't look in (a link to a folder, or one that can't be read), empty when there is none.
