# Stop Rules

Stop and ask the user before:

- Deleting or reverting user work.
- Running destructive filesystem, database, or deployment commands.
- Adding new dependencies or frameworks.
- Changing public APIs, schemas, migrations, or authentication behavior.
- Handling secrets, credentials, payment data, or production systems.
- Expanding into a wide refactor that is not required by the objective.

Stop and summarize when:

- The same verification fails after three materially different fixes.
- The task goal or acceptance criteria are unclear.
- Required credentials, services, or approvals are missing.
- Continuing would create cost, time, or risk outside the stated task.
