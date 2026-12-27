# Overlap — engineering rules

This is the original two-player Unity jam game. Preserve the upstream `main`, `final` and `New-branch` histories, the credits and the core runner/shooter role-swap identity. Work from `modernization`, based on final jam commit `60c3e2ac57e78e08004500457ea5c5cc22c28f6d`. Unity project root: `Overlap/`.

## Start with evidence
- Before implementation or dispatch, complete the code investigation in [docs/symphony/KICKOFF.md](docs/symphony/KICKOFF.md). Do not pretend a plan is an audit.
- Use actual source paths, scenes, serialized references, package versions, test results and the exact installed Unity Editor version. Distinguish observed behavior, hypotheses and design proposals.
- Keep the original rules intact during migration. Do not rewrite the game or change visuals/input mechanics in the migration ticket.
- Never edit a scene, prefab or asset without preserving Unity GUIDs and paired .meta files. Keep generated caches, build outputs, credentials, licenses and machine paths out of Git.
- Prefer deterministic plain C# for game rules where the audit supports it. Keep presentation and Unity input separate. Use small reviewed changes, edit/play mode tests and reproducible game seeds. Run the smallest check that covers the risk; for migration, verify import/compile and original scene flow. Record failures and checks not run.
- Reuse the existing skill repository, especially Rive and Unity skills. Inspect actual Unity runtime compatibility before adding dependencies; prefer simple Unity-native motion where appropriate. No speculative tools/packages or wholesale asset rewrites.
- Keep Notion and repository docs consistent; GitHub issues own acceptance criteria and dependencies. Treat game ideas as experiments, not approved balance numbers.

## Symphony and unattended work
Follow [docs/symphony/README.md](docs/symphony/README.md). Only the lead dispatches a reviewed, dependency-ready issue. The worker changes only its isolated checkout, locally commits intended code and records verification. No remote pushes, PRs, closing issues, deployment, builds uploaded or merges to remote branches during the overnight run. Local integration into modernization is allowed after review and passing checks. Keep incomplete work and report blockers; never claim an unrun test passed.

## Local development and review

Use the [setup, smoke test and Editor commands](docs/DEVELOPMENT.md). Read the relevant project skill before changing [gameplay](docs/skills/overlap-gameplay/SKILL.md), [art and motion](docs/skills/overlap-motion/SKILL.md) or [QA](docs/skills/overlap-qa/SKILL.md). Prefer the official Unity CLI and Pipeline. Keep personal agent configuration outside Git.

- The lead records the base and assigns one owner per changed area. Coordinate shared scenes, prefabs, input settings and package files before editing. A worker owns its isolated diff and evidence. The lead owns integration, global setup and human review.
- Check status before edits. Stage explicit paths with metadata and make a local issue-specific checkpoint after each coherent, verified change. Preserve partial work with its failures documented. If Git metadata is read-only, leave the file list and commands in ignored Temp/symphony-report.md.
- Review the diff against the base, including untracked files, serialized links and lock changes. Record the exact Editor, commands, results, Console errors, evidence paths and unrun checks. Reproduce key claims before integration. Never push directly to the default branch.
