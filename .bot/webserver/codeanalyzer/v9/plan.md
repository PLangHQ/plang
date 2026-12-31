# v9: stage 2 run 2, the fix after v8 (165d23d67..f7459d58c)

v6 to v8 read the run from 918a8baab to 165d23d67. New since: one catch in the body read, and its tests.

1. Read the request's two files whole: is there another way past `after request`?
2. Run the webserver tests; mutate the two new arms (announced, reverted).
3. Bench birth and request.
