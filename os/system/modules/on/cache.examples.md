`on.cache` is the action behind a "cache it" clause ("cache for 5 minutes", "cache the result 1 hour"). It comes right after the action whose result it caches. A cached result is `%!data%`, as if the action had run.

Step text: `get https://example.com/rates, cache for 5 minutes, write to %rates%`
Formal: `http.request(Url="https://example.com/rates"); on.cache(Duration="5m"); variable.set(Name=%rates%, Value=%!data%)`

Step text: `read %path%, cache 1 hour sliding`
Formal: `file.read(Path=%path%); on.cache(Duration="1h", Sliding=true)` — each hit keeps the entry another hour.

Step text: `call LoadUser id=%id%, cache 10 minutes by "user-%id%"`
Formal: `goal.call(Name="LoadUser", Parameter=[{id: %id%}]); on.cache(Duration="10m", Key="user-%id%")` — one entry per user. Left out, the key is who runs the step, where it stands and what it runs with, so `call GetPrice product=%product%, cache for 10 minutes` keeps one entry per product. An empty named key is an error. A called goal that uses a variable it isn't passed isn't seen by the key, and neither is a data source the goal sets itself (`set data source users/%user.id%` in `Read`): pass the id (`call Read id=%user.id%, cache for 10 minutes`) or name the key (`cache 10 minutes by "read-%user.id%"`).
