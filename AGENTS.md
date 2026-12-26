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
