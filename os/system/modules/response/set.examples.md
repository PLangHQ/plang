Step text: `set response status 404`
Formal: `response.set(Status=404)`

Step text: `return status 204`
Formal: `response.set(Status=204)` — a status returned to whoever asks is the answer's status, not a return from the goal.

Step text: `set response header "Content-Language" to "is"`
Formal: `response.set(Header={"Content-Language": "is"})`

Step text: `set cookie "lang" to %lang%, expires in 7 days`
Formal: `response.set(Cookie={"lang": %lang%}, Expires="7d")`
