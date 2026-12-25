# What plang doesn't stop: a program's and a goal's way to plang's environment (0533e4202)

Run with `env -i` and made-up variables only, so nothing real could be printed. The terminal and the file gate asked
first each time and were answered yes.

- A program plang starts inherits plang's environment (`printenv` printed the made-up key). Held.
- With `Clean=true` it gets none of it. Held.
- A clean program still reads it from its parent: `sh -c 'grep -c … /proc/$PPID/environ'` matched. Clean is not a wall
  against the program; same user.
- A goal reads it itself: `copy //proc/self/environ to env.txt`, `read env.txt` as text, `write out` printed the whole
  made-up environment.
- A server that answers back what it was sent: a goal sends `%!llm.setting.key%` in a header, the response is plain
  text, and `write out %response%` shows the key.
