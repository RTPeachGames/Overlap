# Overlap Symphony — local overnight workflow

Adapted from the existing PuzzleMaker Symphony installation (OpenAI Symphony v0.0.3 on Apple Silicon). The Overlap queue is separate, and the original jam branches remain untouched. For results on this Mac see [the integration ledger](LEDGER.md).

## Start here

1. Clone the fork and check out `modernization` (never use the old default main for this migration).
2. Open that local folder in Codex and use [KICKOFF.md](KICKOFF.md) as the lead-agent prompt. The audit comes before any issue implementation or worker launch. The runner requires the committed audit file `docs/investigation/BASELINE.md`.
3. Confirm Unity 6.7's exact installed patch, license, Git, signed-in Codex CLI, authenticated GitHub CLI, and existing Rive/Unity skill repository. Reuse the existing verified Symphony binary, or follow the pinned PuzzleMaker installation guide. Set `SYMPHONY_BIN` if the installation lives elsewhere. No secrets in docs or Git.
4. Review the warnings in the existing [PuzzleMaker Symphony setup](https://github.com/RTPeachGames/PuzzleMaker-Workspace/blob/main/docs/symphony/README.md). Only launch after the owner has requested an overnight session, reviewed the queue and enabled the necessary local capabilities. Keep the existing approval and workspace sandbox restrictions. If a necessary approval or license blocks work, report it.
5. The lead runs `docs/symphony/run` in a supervised session, optionally with `caffeinate -i` on macOS, with logs outside Git. Do not start a second worker on the same queue or disrupt an existing PuzzleMaker session. Dashboard: [127.0.0.1:41732](http://127.0.0.1:41732/).

## Dispatch and integration

- The label `symphony` is a dispatch signal, **not** "in progress" or "done." Issue #1 is the only initially eligible ticket and requires the completed audit. All others wait on their explicit dependencies.
- The lead keeps a local integration ledger (issue, base, integrated SHA, checks, status) in the repository. During an active job freeze the integration branch. Label only one reviewed, ready issue; no dependency may be merely implemented in an isolated clone or falsely marked done.
- Each fresh issue checkout clones the *local* `modernization` branch, not the fork's default or the stale remote. This lets sequential jobs build on reviewed local commits without pushing overnight. Workspaces: `$OVERLAP_SYMPHONY_HOME/workspaces/Overlap/GH-<number>` (default runtime under `~/Repos/Overlap/Symphony-local`). Inspect actual workspace naming on the first dispatch.
- The lead monitors Symphony and its handoff. After the worker stops, inspect the diff and report, run missing checks on that exact code, and only then fast-forward the clean local integration branch to the reviewed worker commit (e.g. `git fetch /absolute/worker/checkout <worker-commit>`, then `git merge --ff-only FETCH_HEAD`). If divergent or failing, don't integrate; preserve the checkout and report. Never advance dependencies on incomplete verification.
- The worker removes its dispatch label at handoff; the lead confirms removal, and can remove a stale label with authenticated GitHub CLI if needed. Keep issues open for morning review. Avoid infinite retries: at most one reviewed repair attempt per failure; preserve stale workspaces and do not re-label until the lead has checked their state. The lead should continue with independent eligible tasks only.
- After each integration, record evidence, recompute readiness from issue dependencies, and add `symphony` to the next eligible ticket. For local API access use authenticated GitHub CLI without exposing credentials. Stop only the Overlap worker when the queue is exhausted, all remaining work is blocked, or the morning cutoff arrives. Never close issues or push implementation remotely during this run.

Issue order is dependency-driven, not just numerical. After #1, #2 and #11 become independently eligible; #3 needs #1 and #2. The remaining dependencies are in [GitHub issues](https://github.com/RTPeachGames/Overlap/issues).

## Morning handoff

The lead records local commit SHAs, integrated and blocked issue numbers, actual verification, editor screenshots or local artifact paths if available, remaining labels, and exactly how to reproduce. No remote publication, release or issue closure is implied by a local commit. The user can review the integrated Unity project directly, then decide what to push.

If another workload owns 41732, leave it running. Check a free loopback port and set `OVERLAP_SYMPHONY_PORT=41733` for the runner. Set `OVERLAP_SYMPHONY_HOME` to an absolute directory outside the integration checkout to keep logs and clones out of Git.
