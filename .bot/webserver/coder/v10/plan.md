# v10: the read of a body always answers

1. Tests first: ten bodies that don't read as what they say they are, with `after request` bound; a body stream that throws something nobody listed; the `@schema` body the review names.
2. `Read` takes `NotSupportedException` as the visitor's, and answers any other exception as the app's own trouble. It never faults, so `Close` can wait for it.
3. A mutation of each arm.
