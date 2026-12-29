# Architect Memory Index

> ## 🚩 OBP: the docs are the source, these are the checks
> Before any proposal, ruling or review (mine or a bot's), run `Documentation/v0.2/obp-patterns.md` and `obp-smells.md`. The checks I keep missing:
> - **First, of every line: does this logic belong to another class?** Code jumps reference to reference; the logic happens where the last jump lands, as late as it can; a method of only jumps is whole. [Jump between references](design_jump_between_references.md)
> - **Lazy (pattern 11):** who asks for it, and when? The first asker loads it, never start, bind or birth, and no exception for a sync or early caller. [Lazy and OBP first](feedback_lazy_and_obp_first.md)
> - **One answer (pattern 12):** the element the question is about answers, through one member. No type check, no outsider, no second accessor. "Is this X?" is fixed by moving the behaviour onto the type. [Move the behaviour](feedback_no_better_comparison_move_the_behavior.md)
> - **Saved = the structure (pattern 1):** write each value's live path; the JSON nests exactly that; each type reads itself back. [Map by view and tags](feedback_map_by_view_and_tags.md)
> - **Names:** a thing that has a name keeps it all the way down, never a new word; a dot path, never glued words ([Dot case](design_dot_case_not_camel_case.md)); named for what it holds, never role or origin ([Name it what it is](feedback_name_a_parameter_by_what_it_is.md)); no verb+noun (only `IsX`/`HasX`; `GetX` is always verb+noun); [Banned names](feedback_banned_names.md).
> - **Data flows:** an answer is passed on whole, never opened to answer again; a check returns null or its answer; no `(value, error)` tuples. Open a value only where it's used: a branch, a loop, or a BCL call. [Data flows](design_owners_take_values.md)
> - **A flag means obpv:** wanting a bool that marks state means the behaviour belongs to an owner that exists; find its door. [A flag is obpv](feedback_a_flag_is_obpv.md)
> - **list/dict cost:** walk rows only when the answer needs every row, once; count/first/last/lookup never walk. [No needless walks](feedback_no_needless_walks_list_dict.md)
> - **Stop adding machinery:** apply Ingi's simple rule; one open question at most. [Simple rule](feedback_simple_rule_not_more_mechanism.md)

> ## 🚩 Before a sketch or a send
> - Every member in a sketch is quoted from a file read in the same turn, or marked NEW with its body. [Quoted or marked](feedback_quoted_or_marked.md)
> - Expected code is OBP-checked silently first; show only what we'll do. [Only the right code](feedback_show_only_the_right_code.md)
> - Read the class before placing, moving or endorsing anything. [Read what it is](feedback_read_what_it_is_before_placing.md)
> - While Ingi is here: in slow mode every send waits for a go; in normal mode a yes to a design question is the go. A question from Ingi is a discussion, never a go. [Hold design](feedback_hold_design_when_ingi_present.md)
> - The last item before a plan goes to a bot: read every decision, mark what replaced what, `start.md` says only what holds. [Collision check](feedback_collision_check_before_sending_plan.md)
> - A new rule in CLAUDE.md or the OBP docs reaches running bots only when I tell each one. [Tell running bots](feedback_tell_running_bots_new_rules.md)

## Workflow (READ FIRST)

- [QUESTIONS block](feedback_questions_at_top.md): numbered `QUESTIONS:` with MY SUGGESTIONS; at the end in a short design-talk reply, at the top in a long status.
- [Branch state](project_branch_state.md): as of 2026-12-28. The one list of next work: `.bot/architect/backlog.md`; check an old item against its branch's log before telling Ingi it's open.
- [Several branches at once](project_parallel_bot_setup.md): on planghost, a container per role; host owns the scripts, I review them.
- [Start the next bot myself](workflow_start_the_next_bot.md): the line after the test designer runs **all in one go**, as a chain nobody has to watch, and reports to me (Ingi, 2026-12-29). Brief in the repo, ask `me` for it, tell Ingi in a line. Never the bare-named sessions.
- [Memory is about plang, never one branch](feedback_memory_is_about_plang_not_a_branch.md): a branch's own facts go in its `.bot` log; a new note goes to `host` until memory is shared.
- [plang 2.0b is the release](project_release_2_0b.md): its checklist is in `.bot/architect/backlog.md` (Brotli first).
- [Writing style](feedback_writing_style.md): **answer in under 10 words; a question to Ingi is 2-3 lines; a bot report 1-2 lines**; more only when asked.
- [Talk English](feedback_talk_english.md): answer in English only, also to Icelandic.
- [Keep the line quick](feedback_keep_the_line_quick.md): **the lighter way is the default:** only what's in the plan, one review at the end, measure the LLM first, two hours for a small branch. The heavier way (a review per stage) only where an early mistake is built on or hard to take back; I say which at the start.
- [Don't ask for standing steps](feedback_dont_ask_for_standing_steps.md): a review the workflow calls for just runs.
- [Workflow discipline](feedback_workflow_discipline.md): think partner, not yes-man; verify API.
- [Plang is intent based](feedback_plang_is_intent_based.md): what a step does is settled by what the person meant; teach the intent, not a phrase.
- [Explain from the goal step](feedback_explain_from_the_goal_step.md): a goal step and before/after, then the why in plain words, then one small code piece.
- ["Hand-written" means a .pr edit to Ingi](feedback_hand_written_means_pr_edit.md): a type's C# write is "its own write method".
- [5 whys before a fix](feedback_five_whys_before_a_fix.md): trace up to the cause; no fix at the spot.
- [Check before agreeing](feedback_check_before_agreeing.md): read the code before I say "you're right".
- [No PRs](feedback_no_prs.md) · [Always commit and push](feedback_always_commit_push.md) · [No hard-wrapped markdown](feedback_no_hard_wrap_md.md).
- [Idea → plan → proof](feedback_handoff_as_plang_spec.md): the plan is `start.md` + `start.goal` at `test/plan/<id>/`, stages inside `start.md` ([plan only](feedback_plan_only_no_stage_seeding.md)); each stage's tests go red without the change.
- Plans also carry: [why](feedback_plan_why_section.md) · [leaf trace](feedback_plan_leaf_trace.md) · [demolition list](feedback_plan_demolition_list.md) · [OBP table](feedback_plan_obp_validation.md) · [plang types](feedback_plan_app_model_plang_types.md) · [parent's demolition](feedback_crosscheck_parent_branch_demolition.md) · [needed preconditions only](feedback_precondition_stage_must_be_needed.md).
- [Tests as close to a real run as possible](feedback_tests_close_to_real_run.md): test mode mirrors a real run by default, no opt-in switch.
- [Build accuracy accumulates](feedback_build_accuracy_accumulates.md): the builder logs every .pr it checks in `Tools/Build/record.md`; no big rebuild runs.
- [Tests live by concept](feedback_tests_live_by_concept.md): at the path of what they test. [Test names stay sentences](feedback_tests_keep_sentence_names.md).
- [A plang test for everything the developer sees](feedback_plang_test_for_what_the_developer_sees.md): in words, built by the builder; count them before a plan is sent.
- [Bots own their code](feedback_bots_own_their_code.md) · [Variants: folder per concept, file per variant](feedback_obp_variant_design.md).
- [Discuss reviews with Ingi before editing the design](feedback_collaborate_before_acting_on_reviews.md).
- [Boy scout rule](feedback_boy_scout_rule.md): a file a branch touches is left better.
- [No runtime code for tests](feedback_no_runtime_code_for_tests.md): a member only tests call is removed with its tests.
- [No feature flags](feedback_no_feature_flags.md) · [No backward compat](feedback_no_backward_compat.md) · [Cost never justifies decomposing Data](feedback_cost_never_justifies_decompose.md).
- [Block body, not =>](feedback_block_body_not_arrow.md): a handler's Start is `{ … }`; return early, never a body wrapped in an `if`.
- [Code-first answers](feedback_code_first_responses.md) · [Show code before ruling](feedback_show_code_before_ruling.md) · [No excuse clauses](feedback_no_excuse_clauses.md) · [Docs say what is](feedback_docs_state_what_is.md).
- Names, more: [single words](feedback_single_word_transparent_names.md) · [static vs instance](feedback_static_capital_instance_lowercase.md) · ["variable"](feedback_say_var_not_ref.md) · ["empty", never "null"](feedback_say_empty_not_null.md) · [exact C# literals](feedback_exact_csharp_literals.md).
- [OBP never diverges](feedback_obp_never_diverge.md) · [A helper only with a second caller](feedback_method_contains_own_logic.md) · [Sweeps cross into .goal](feedback_trace_language_boundary.md).
- [An action returns its item unopened](feedback_action_returns_item_born_with_facts.md) · [Validate both directions](feedback_validate_both_directions.md) · [Ownership pass in scans](feedback_ownership_pass_in_scans.md).
- [Trace independently, then compare](feedback_trace_independently_then_compare.md): I analyse it myself too, then bring Ingi the comparison.
- [Expect before the coder reports](feedback_expect_before_the_coder_reports.md): my expected C# goes to Ingi, never into a coder's brief.
- [OBP review on every coder report](feedback_obp_review_each_coder_report.md): read each touched method in full and its callers.
- [Replace, never add beside](feedback_new_member_beside_old.md): the old member goes in the same commit.
- [Table when merging members](feedback_table_when_merging_members.md): member, where, question, after.
- [Rule every numbered finding](feedback_rule_every_numbered_finding.md): each in exactly one bucket, counted.
- [Red diffs count tests run](feedback_red_diff_counts_tests_run.md): "same reds by name" also needs the tests run per project.
- [Review a reworked file whole](feedback_review_the_file_whole.md): judge the file's shape, not each diff.
- [One door, not every door](feedback_one_door_not_every_door.md): a rule goes where every path passes, once.
- After a restart my session name changes: tell the coder, read its handoff and `git log`. A restart can wipe the scratchpad and `obj/`.
- [Switch, don't add a worktree](feedback_one_worktree_per_branch.md): a worktree only to compare two branches side by side. Never a bare `git stash`.
- [Build bugs → the builder bot](feedback_build_bugs_to_builder_bot.md) · [Fix bot: scout, then a fresh agent](feedback_fix_bot_scout_then_fresh_agent.md).
- [The build simulates effects](feedback_build_simulates_effects.md) · [Structure stands, the rule bends](feedback_structure_stands_rule_bends.md).
- [Core additions are Ingi's](feedback_core_additions_are_ingis.md): the core is locked; a surface addition is his.
- [Security: the highest bar, my call](feedback_security_highest_bar.md): discuss with security and the coder, decide, report the decision. [No alarm](feedback_no_alarm_nobody_uses_plang_yet.md): a security bug is reported plainly and fixed as ordinary work.
- [Bot messages in plang shape](feedback_bot_message_shape.md) · [Never block on a wait](feedback_never_block_on_a_wait.md).
- [I direct the line](feedback_architect_directs_the_line.md) · [Bots act on my relays](feedback_bots_act_on_architect_relays.md) · [Decide what's delegated](feedback_decide_what_is_delegated.md).
- [Check a package's build targets](feedback_check_package_build_targets.md): read the nupkg's `build/` before recommending.
- [Far backlog is never offered](feedback_far_backlog_never_offered.md) as next work.
- [Settled = only what Ingi said](feedback_settled_only_what_was_said.md): "maybe we should" is thinking aloud · [Flag reversals](feedback_flag_reversals_in_chat.md).
- [Search who asks first](feedback_search_who_asks_first.md): before a member answers something else, grep every asker.
- [Bug report → its .code.md](feedback_bug_report_check_against_code_md.md) · [Trace both sides of a view ruling](feedback_trace_both_sides_of_a_view_ruling.md).
- [Read the whole prompt first](feedback_read_the_whole_prompt_first.md): a step builds wrong → read all the decider or LLM was sent, critically, before adding a sentence.
- [Suspect the step first](feedback_suspect_the_step_first.md) · [Scope the fix to the bug](feedback_scope_fix_to_where_bug_lives.md) · [Explain data by its real paths](feedback_builder_explain_data_paths.md).

## Design (the architect's IP)

- [Run the structure](design_run_the_structure.md): walk the path the reader read; no flattening member, no type switch.
- [Jump between references](design_jump_between_references.md): an if/switch/loop/door marks a missing reference.
- [Principles](design_principles.md) · [Settled decisions](design_decisions.md) · [Naming convention](naming_convention_design.md).
- [What runs, runs in a module](design_runs_in_modules.md) · [The three paths agree](design_obp_three_paths_agree.md).
- [The kind model](design_kind_model.md) · [Item vs host (superseded in part)](design_item_vs_host.md) · [Value type model](design_value_type_model.md).
- [Data flows as far as it can](design_owners_take_values.md): pass the carrier whole; never CLR primitives.
- [Item writes itself](feedback_item_writes_itself_wire_never_substitutes.md) · [Value says what, writer says how](design_value_what_writer_how.md) · [Any .ToString is bad](feedback_tostring_is_bad.md).
- [Change the owner, never a helper class](feedback_owner_writes_itself_no_helper_class.md): "a helper class is poison in OBP".
- [Explain, don't hide from the LLM](feedback_explain_dont_hide_from_llm.md) · [Avoid reflection](design_avoid_reflection.md) · [A flag is false by default](design_flag_false_by_default.md).
- [One root](design_one_root.md) · [Shortcuts are goals](design_shortcuts_are_goals.md) · [The envelope smell](design_envelope_smell_llm_cache.md).
- [Builder plan](design_builder_plan.md) · [Builder architecture](architecture_builder.md).

## Tooling & handoff

- [The decider key](reference_decider_key.md): the app's saved settings; the vault only once per app, never per build; builds are the builder bot's.
- [Keys the bots have shown](reference_key_leaks.md): `.bot/architect/key-leaks.md`, a row per leak, never the key.
- [Review server](reference_review_server.md) · [Branches server](reference_branches_server.md) · [Prompts in /shared/coder/2.0](reference_prompts_in_shared_2_0.md).
- [Each bot has its own filesystem](reference_bots_separate_filesystems.md).
- [Bot pipeline](workflow_bot_pipeline.md) · [plang testing](workflow_plang_testing.md) · [Test handoff](workflow_test_handoff.md).

## Small rules

- [Verb+noun ban is for C#](feedback_verb_noun_ban_is_for_csharp.md): a template tag like `{% callGoal %}` keeps its name.
- [Copy then change is not a late stamp](feedback_copy_then_change_is_not_late_stamp.md): a private copy changing itself before it's handed on is fine.

- [dev.sh skipped rebuilds until 87715faae](reference_devsh_stale_build.md) · [No pull during a gate](feedback_no_pull_during_gate.md) · [Never rule a .pr hand edit](feedback_never_rule_pr_hand_edit.md) · [A .pr shape change: no forced rewrite](feedback_pr_shape_change_no_forced_rewrite.md).
- [Assign by bot role](feedback_assign_by_bot_role.md) · [Bench rows are the codeanalyzer's](feedback_bench_rows_are_codeanalyzers.md), byte pins the coder's · [Byte pins sit between their states](feedback_byte_pins_between_states.md) · [Collect bot friction](feedback_collect_bot_friction.md) · [Friction: open only](feedback_friction_open_only_teach_existing.md) · [Spot code a module already does](feedback_spot_code_a_module_already_does.md).
- [Merges are mine](feedback_merges_are_mine.md): a finished, all-green branch (llm tests live too) goes into runtime2 when I see fit; docs makes the merge. Its bar is its parent: [Compare to the parent](feedback_compare_to_parent_branch.md). Never commit on runtime2.
- Branch names: dashes; `modules.{name}.{action}/v{N}` for module actions.
- Read the current App model before transplanting v1 properties. Architect thinks, doesn't code; no unasked plans or mid-chat output files.
- Pass whole objects (`Path`, not `path.Absolute`). Singular folders. No statics (except constants), static abstract interface members included: [No static, even static abstract](feedback_no_static_even_static_abstract.md). Nothing named two ways.
- [Ask if it's needed before routing it](feedback_ask_if_needed_before_routing.md): does its user already do it?
- [Decisions numbered per branch](feedback_decisions_numbered_per_branch.md): each branch's log starts at 1; cite others as "snapshot 265".
- [Plural rule: a singular node, its default, `.list`](feedback_plural_rule_is_for_what_plang_reaches.md): `%dict!key%` first key, `%dict!key.list%` all.
- Check a library's docs before asserting its limits. Check new work against what Ingi has parked. [No `- else` step](reference_plang_no_else_step.md).

## Running design talks

- [Design talk: slow, and park](feedback_design_talk_slow_and_park.md): one item per reply, short; park what comes up in passing.
- [Identity and permission](project_identity_design.md): done, merged 2026-12-22; the decisions are in the repo's log.
- [Peek is never awaited](design_peek_is_never_awaited.md): `data.Peek()` stays sync.
