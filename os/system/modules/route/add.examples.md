Step text: `add route "/article/%id%(number)", call /article/Show`
Formal: `route.add(Path="/article/%id%(number)", Goal=goal.call(Name="/article/Show"))` — the path is kept as the step writes it, the parentheses with it.

Step text: `add route "/upload", POST, max 5 mb, timeout 2 min, call /file/Save`
Formal: `route.add(Path="/upload", Method="POST", Size="5 mb", Timeout="2m", Goal=goal.call(Name="/file/Save"))` — the size and the timeout are the route's own.

Step text: `add route "/hook", POST, no signature, call /hook/Take`
Formal: `route.add(Path="/hook", Method="POST", Unsigned=true, Goal=goal.call(Name="/hook/Take"))`

Step text: `add route "/news", call /page/News to %server%`
Formal: `route.add(Path="/news", Goal=goal.call(Name="/page/News"), Webserver=%server%)`

Step text: `add route "/news", call /page/News to webserver example.com`
Formal: `route.add(Path="/news", Goal=goal.call(Name="/page/News"), Webserver="example.com")`
