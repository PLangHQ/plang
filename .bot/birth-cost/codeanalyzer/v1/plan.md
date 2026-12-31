# birth-cost review, plan

Scope: `13682d2fa..6760dd8fb`, the ten files under `PLang/app`, each read whole.

1. Loader (`goal/list`, `goal/setup`): two loads at once, a change between stat and read, a goal held from the app's
   origin, a refused and a waiting stat. Probe what reading alone can't settle; mutate the new guards.
2. Made late and shared: action defaults and child steps, frame tags, context values and trace. Races by reading,
   then a probe for the ones that look open.
3. Locked core: list every added or widened non-private member.
4. Tests: run the branch's classes; each guard removed should turn one red.
5. Bench: birth and request on 13682d2fa, then on 6760dd8fb, same sitting. Row 6 with and without.
