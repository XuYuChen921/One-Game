# Codex Longrun Runbook

Purpose: make long-running Codex work reviewable, recoverable, and bounded.

Default loop:

1. Confirm the objective, non-goals, done criteria, and review gates.
2. Inspect the repository and identify the smallest useful next milestone.
3. Implement one bounded step.
4. Verify with the narrowest meaningful check.
5. Record status, evidence, and next action.
6. Repeat until done criteria pass or a stop rule triggers.

Operating rules:

- Prefer project files over chat memory for important state.
- Keep implementation scoped to the active milestone.
- Use existing project conventions and commands.
- Do not hide uncertainty. Record it in `STATUS.md` and ask only when it materially changes the task or risk.
- Before context-heavy or risky work, update `HANDOFF.md`.
