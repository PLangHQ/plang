# v10 — the permission gate, mapped (asked by the architect; no code)

Which things besides `permission.check` can make the gate's answer ok: run each in the built binary at 5bdf11332, for
read, write, delete and execute, a sub app against its maker's folder, and a top-level app outside its own. All targets
are throwaway files in the session's scratch folder, judged by what is on disk. Then a view on the rule.
