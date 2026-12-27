---
name: overlap-qa
description: Select and report Overlap verification, from Edit Mode smoke to two-player gameplay evidence.
---

1. Record the base, candidate diff and Unity patch. For docs inspect links and commands. For code or package changes run the [smoke command](../../DEVELOPMENT.md#smoke-test) and focused tests. Check XML counts, log errors and package resolution.
2. For runtime changes use a disposable project and the [Pipeline loop](../../DEVELOPMENT.md#live-editor). Confirm frames advance. Save the Console cursor first. Keep captures and logs in Temp/.
3. For flow or input, follow [the migration route](../../investigation/MIGRATION.md). Exercise Space, tutorial goal and skip, supported and blocked steps, both shot directions, Win and swapped keys, death and restart. Check Escape separately against the known stall. Direct Game launch skips the opening audio graphs.
4. Identify physical versus simulated input and any forced positions. Report seed if used, expected and actual behavior, failed checks, untested paths and artifact names. A passing smoke test covers only scene order and role links.
