# auditor v1 on sensitive — plan

Asked by the architect: audit at d6cefe3c5 (parent runtime2 d200c5ae4). Written beside the work, not before it.

1. Read decisions 1-103, `View.cs` whole, the last reports.
2. Find every place that sends or saves; check it is judged.
3. Locked core: what is new, against the decision that approved it.
4. Late files (91-103).
5. Mutations: guards that no test would miss.
6. Gate: build, C# sweep, `plang --test`, without the container's keys.
