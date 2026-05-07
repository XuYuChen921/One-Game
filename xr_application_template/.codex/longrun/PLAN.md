# Plan

Status values: `pending`, `in_progress`, `done`, `blocked`.

| Status | Milestone | Acceptance Criteria | Validation |
| --- | --- | --- | --- |
| done | Define scope | Objective has done criteria and non-goals | Reviewed `OBJECTIVE.md` |
| done | Discover current and target SDK versions | Current package layout is documented; target versions are confirmed from official release/package sources | Inspected `Packages`, `ProjectSettings/ProjectVersion.txt`, PICO release metadata, and Unity package registry |
| done | Update Quest/Meta Unity package pins | `manifest.json` and `packages-lock.json` pin compatible Quest/OpenXR versions | Parsed JSON and inspected selected package entries |
| done | Update embedded PICO package | Active embedded `com.unity.xr.picoxr` package contains PICO 3.4.0; old package is backed up outside active `Packages` root | Inspected PICO `package.json` and active package directories |
| done | Verify Unity project import if possible | Unity batchmode import/compile succeeds, or missing Unity executable is recorded | Ran `D:\Unity Editor\2022.3.48f1-x86_64\Editor\Unity.exe -batchmode -quit -projectPath ...` |
| done | Final longrun handoff | Status, log, decisions, and handoff summarize evidence and remaining gaps | Reviewed `.codex/longrun/*.md` |

Planning rules:

- Each milestone should be small enough to verify independently.
- Add validation commands before claiming work is done.
- Update statuses as work progresses.
