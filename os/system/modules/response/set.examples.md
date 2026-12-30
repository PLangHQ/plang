Step text: `set response status 404`
Formal: `response.set(Status=404)`

Step text: `set response header "Content-Language" to "is"`
Formal: `response.set(Header={"Content-Language": "is"})`

Step text: `set cookie "lang" to %lang%, expires in 7 days`
Formal: `response.set(Cookie={"lang": %lang%}, Expires="7d")`
