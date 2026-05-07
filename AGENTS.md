<!-- codex-longrun:start -->
## Codex Longrun Protocol

When the user asks for long-running, overnight, autonomous, or managed execution, use the project-local longrun files under `.codex/longrun`.

- Read `.codex/longrun/RUNBOOK.md` first, then `OBJECTIVE.md`, `PLAN.md`, `STATUS.md`, and `HANDOFF.md`.
- Keep `STATUS.md`, `LOG.md`, and `HANDOFF.md` current while working.
- Treat `OBJECTIVE.md` done criteria and `PLAN.md` validation commands as the acceptance contract.
- Continue autonomously through low-risk implementation and verification steps.
- Stop only when a stop rule in `.codex/longrun/STOP_RULES.md` triggers, the task is complete, or the user redirects.
- Before ending a turn, update `HANDOFF.md` with current state, evidence, blockers, and the next action.
<!-- codex-longrun:end -->

## Unity 托管规则

- 后续涉及 Unity 工程的重复执行、生成、检查和日志扫描，优先使用 `Tools/UnityOps/unity_managed.sh`。
- Unity 工程路径默认为 `/Users/ares/Desktop/OneGame/xr_application_template`。
- 允许 Codex 维护 `Assets/Gameplay/OneGamePrototype` 下的灰盒原型脚本、Editor 工具、生成场景和占位资源。
- 不自动修改 BNG Framework、PICO SDK、Packages 或高风险 ProjectSettings。
- 不自动升级 Unity、替换渲染管线、删除用户手工美术资源、接入真联网、账号、数据库、支付或服务器。
- 需要头显手感、美术风格、VR 舒适度和镜头体验判断时，必须向用户确认。
