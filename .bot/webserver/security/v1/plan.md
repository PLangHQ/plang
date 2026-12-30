# webserver stage 1, security: plan

Read the diff against runtime2 (merge base bd90c71a3) as blue team, then as somebody who sends requests:

1. The branch's code: the goal reload in `goal/list/this.cs`, `route.address`, the eight stubs, `RequireSignature.goal`.
2. The brief's two questions: can anything from outside end up as who somebody is (doubts 1, 4, 6), and what
   "What must hold" and "What a signed request is" are missing.
3. Probe by running where the answer hangs on it: a throwaway C# test over plang's own format, removed after.
