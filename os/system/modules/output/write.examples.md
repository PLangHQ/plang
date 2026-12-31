Step text: `write out "Welcome back, %user.name%"`

Step text: `show %message% to the user`

Step text: `print %result%`

Step text: `write out file "brochure.pdf"`
Formal: `file.read(Path="brochure.pdf"); output.write(Data=%!data%)` — `write out file …` writes out what the file holds: the file is read, then written. It saves nothing, and `Data` is not the file's name as a text.

Step text: `write 'hello' to echo`
Formal: `output.write(Data="hello", channel="echo")` — a bare `to <name>` routes to that channel; the unquoted `echo` is the channel name, never dropped.

Step text: `write %error.Message% to "errors" channel`
