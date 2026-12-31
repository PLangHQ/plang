# v21: what in codeanalyzer v39 is the builder's

Read the review and the coder's v44. The fix changes what a build does with a path holding a `%`, and one path I teach
holds one (`%!db.source["users/%user.id%"]`), which I did not measure in v19. Measure it.
