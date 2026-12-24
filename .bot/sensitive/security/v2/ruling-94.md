# security: ruling 94, another way into a setting (run at d105caf2c's code, before 94 is built)

**Yes: a path whose root is an ordinary variable.** A setting read into a variable is the same instance, and a write
through it lands in the run's settings (`type/item/setting/this.cs:193`, `context.Setting.Set`). No `!` in the path.

    set %s% = %!http.request.setting%
    set %s.defaultheaders% = %form%           (%form% = {user, password as sensitive})
    get http://any/

The server got `password:` with its characters. Also run, same result: the setting handed to a goal
(`call Write target=%!http.request.setting%`, then `set %target.defaultheaders% = %form%`), and held in a dict
(`set %box% = {"h": %!http.request.setting%}`, then `set %box.h.defaultheaders% = %form%`).

So a rule keyed on the written name misses it. Close: judge when the walk in `Set` (`variable/code/this.cs`) meets a
setting on the way, whatever the root is called. Or refuse a write into a setting through any root but a `!` name.

By reading, nothing else: `run app … setting=` writes `%!app.…%` paths through the same `Set` (a literal naming a secret
has lost its written form there, so it stops: closed); saved rows are written from a run's values, which passed; the
other list and dict actions add no secret to a setting that is sent.
