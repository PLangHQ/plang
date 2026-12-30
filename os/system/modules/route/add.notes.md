Path — the address, exactly as the step writes it. A `%name%` in it is a value the address will hold, which the goal gets when a request comes: it is no variable of this step and needn't exist. The type in parentheses after it (`%id%(number)`) belongs to the path.
Goal — the goal.call that answers a request to the address: held by this action, never beside it, since it runs when a request comes.
Method — GET, POST, … when the step says one; left out, GET.
Size — the most a request to this address may send · say: `max 20 mb`.
Timeout — how long the goal may take for one request · say: `timeout 5 min` · builder: this option, never an on.timeout clause: adding the route takes no time, the request does.
Unsigned — true when the step says `no signature`: a request that isn't signed is taken too.
Webserver — the server the route is added to · say: `to %server%`, `to webserver example.com` · builder: the variable, or the host as a text; left out when the step names none.
