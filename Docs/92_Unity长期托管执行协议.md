# 92 Unity长期托管执行协议

文档状态：已确认  
更新时间：2026-04-29  
所属项目：OneGame  
关联文档：00_策划文档索引.md、09_后续待策划问题清单.md、90_Unity灰盒原型元素模型与组件规格.md、91_Unity灰盒原型场景清单与生成器规格.md

## 1. 目标

本协议用于明确后续由 Codex 长期托管 Unity 工程时的执行方式、权限边界、验证标准和停止规则。

托管目标不是代替最终人工审美判断，而是让 Unity 工程的重复性开发、生成、检查、日志分析和灰盒验证尽量自动化。

## 2. 托管范围

Codex 可以长期负责：

- 编写和维护 Unity Editor 工具。
- 编写和维护 Unity 批处理脚本。
- 用 batchmode 执行生成、检查、导出、配置扫描等低风险任务。
- 读取 Unity 日志并定位编译错误、Missing Script、Missing Reference、资源路径问题。
- 根据策划文档生成灰盒场景、占位模型、基础交互对象和测试用数据。
- 更新 1.0 原型相关文档、长跑记录、验证记录和交接记录。
- 反复执行同一类验证，直到通过、明确失败原因或触发停止规则。

Codex 不自动负责：

- 真头显手感的最终主观判断。
- 最终美术质量判断。
- 未经确认的大规模资源删除。
- Unity 版本升级。
- 项目渲染管线替换。
- 新增大型第三方依赖。
- 真多人联网架构接入。
- 付费、账号、数据库、服务器和线上发布操作。

## 3. 默认 Unity 工程信息

Unity 版本：

- `2022.3.62f2c1`

Unity 可执行文件：

- `/Applications/Unity/Hub/Editor/2022.3.62f2-arm64/Unity.app/Contents/MacOS/Unity`

Unity 工程路径：

- `/Users/ares/Desktop/OneGame/xr_application_template`

灰盒原型目录：

- `Assets/Gameplay/OneGamePrototype`

批处理日志目录：

- `xr_application_template/Logs`

## 4. 托管脚本

托管脚本入口：

- `Tools/UnityOps/unity_managed.sh`

当前支持命令：

```bash
Tools/UnityOps/unity_managed.sh generate-greybox
Tools/UnityOps/unity_managed.sh validate-greybox
Tools/UnityOps/unity_managed.sh validate-route
Tools/UnityOps/unity_managed.sh validate-runtime-smoke
Tools/UnityOps/unity_managed.sh reimport-ui-art
Tools/UnityOps/unity_managed.sh generate-ui-preview
Tools/UnityOps/unity_managed.sh validate-ui-preview
Tools/UnityOps/unity_managed.sh check-ui-art
Tools/UnityOps/unity_managed.sh check-greybox
Tools/UnityOps/unity_managed.sh scan-log
```

命令用途：

- `generate-greybox`：关闭同工程 Unity 后，通过 batchmode 执行灰盒生成器。
- `validate-greybox`：关闭同工程 Unity 后，通过 batchmode 执行灰盒自动验证器，输出验证报告。
- `validate-route`：关闭同工程 Unity 后，通过 batchmode 验证核心场景路线和传送目标出生点。
- `validate-runtime-smoke`：关闭同工程 Unity 后，通过 batchmode 执行运行时烟测，专门检查资源点初始化、TMP 材质误用和 BNG 桌面模拟器锚点问题。
- `reimport-ui-art`：关闭同工程 Unity 后，通过 batchmode 重新导入 UI PNG 为 Sprite。
- `generate-ui-preview`：关闭同工程 Unity 后，通过 batchmode 生成 UI 预览场景和第一批 P0 UI 组件 Prefab。
- `validate-ui-preview`：关闭同工程 Unity 后，通过 batchmode 验证 UI 预览场景和第一批 P0 UI 组件 Prefab。
- `check-ui-art`：不启动 Unity，只检查 UI PNG、效果图、源图集和 UI 清单数量。
- `check-greybox`：不启动 Unity，只检查场景、材质、预制件、布局报告和 Build Settings。
- `scan-log`：扫描 Unity 日志中的成功标记和常见致命错误。

执行规则：

- Unity 同一工程不能同时运行多个 batchmode。
- 托管脚本已经加入本地锁：`xr_application_template/Temp/onegame_unity_managed.lock`。
- 后续 Unity batchmode 验证必须按顺序执行，不并行执行。

可覆盖环境变量：

```bash
UNITY_BIN="/path/to/Unity" Tools/UnityOps/unity_managed.sh check-greybox
UNITY_PROJECT="/path/to/project" Tools/UnityOps/unity_managed.sh check-greybox
```

## 5. 标准托管流程

每次涉及 Unity 的长期任务，默认按以下流程执行：

1. 读取 `.codex/longrun/HANDOFF.md`、`STATUS.md`、`PLAN.md` 和本协议。
2. 判断任务是否属于低风险托管范围。
3. 如需改代码，先限定写入目录和目标，不修改 BNG 原始目录。
4. 用 Editor 工具或 batchmode 执行任务。
5. 扫描日志。
6. 检查生成资源数量、Build Settings、场景结构和关键对象。
7. 把结果写回 `.codex/longrun/STATUS.md`、`LOG.md`、`VERIFY.md`、`HANDOFF.md`。
8. 若任务影响策划范围，同步 `Docs/00_策划文档索引.md` 和 `Docs/09_后续待策划问题清单.md`。

## 6. 当前已验证基线

截至 2026-04-29，已验证：

- `generate-greybox` 对应的 Unity batchmode 已成功执行。
- 日志包含 `OneGame 1.0 greybox generated.`。
- 日志包含 `Exiting batchmode successfully now!`。
- 已生成 9 个 `.unity` 场景。
- 已生成 31 个材质。
- 已生成 5 个基础体预制件。
- 已生成 `OG_GreyboxLayoutReport.md`。
- Build Settings 已包含全部 9 个灰盒场景。
- 初步日志扫描未发现编译失败、构建失败、致命错误或常见运行异常。

截至 2026-04-29 19:31，已新增灰盒自动验证器：

- Unity 菜单：`OneGame/Prototype/Validate 1.0 Greybox`
- 批处理方法：`OneGamePrototype.EditorTools.OGPrototypeGreyboxValidator.ValidateGreyboxBatch`
- 托管命令：`Tools/UnityOps/unity_managed.sh validate-greybox`
- 验证报告：`Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxValidationReport.md`
- 当前验证结果：9 个场景、Build Settings、玩家出生点、传送门、NPC、怪物、资源点、背包、神秘书本、储物箱、农田、制作站、副本控制器、Missing Script、Missing Reference 均通过，错误 0、警告 0。
- 灰盒验证器已检查每个场景的玩家出生点高度、不可见安全地板碰撞层、BNG 玩家本体高度、`MinElevation` 和 `CharacterController` 安全参数。

重要工程修正：

- 原 `OGPrototypeRuntime.cs` 中包含大量 `MonoBehaviour`，在 Unity 场景序列化中不稳定。
- 已拆分为每个运行时类型一个同名 `.cs` 文件，保留 `OGPrototypeRuntime.cs` 作为说明占位文件。
- 拆分后重新生成 9 个场景，脚本引用已变为稳定的 `guid` 引用。

截至 2026-04-29 19:42，已新增路线验证器：

- Unity 菜单：`OneGame/Prototype/Validate 1.0 Route`
- 批处理方法：`OneGamePrototype.EditorTools.OGPrototypeRouteValidator.ValidateRouteBatch`
- 托管命令：`Tools/UnityOps/unity_managed.sh validate-route`
- 验证报告：`Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxRouteReport.md`
- 当前验证结果：第一小时路线和第二章入口路线均通过，错误 0、警告 0。
- 已补充森林返回出生点 `ForestReturn` 和矿道返回出生点 `MineReturn`，用于副本出口回到正确区域。

截至 2026-04-29 20:06，已修复 Play 后玩家掉到地下的问题：

- 玩家出生点从地面高度调整为 `(0, 1, -8)`。
- 每个生成地面下方新增不可见 `*_SafetyCollider` 厚碰撞盒。
- `OGSceneSpawnResolver` 增加跌落检测，玩家低于 `y=-5` 会自动回到目标出生点。
- 生成的 BNG XR Rig 实例将 `MinElevation` 调整为 `-5`，并保留 Default Layer 为可落地层。
- 已重新生成 9 个场景。
- `validate-greybox` 通过，报告 239 行，错误 0、警告 0。
- `validate-route` 通过，报告 102 行，错误 0、警告 0。

截至 2026-04-29 20:35，已新增 UI 图像生成和导入流程：

- 新增 `Docs/93_UI图像生成与切图流程.md`。
- 新增 `Tools/UIArt/onegame_ui_art_pipeline.py`。
- 新增 `OGUIArtImporter.cs`，自动将 `Assets/Gameplay/OneGamePrototype/UIArt` 下的 PNG 导入为 Sprite。
- 已生成 23 个核心 UI PNG、40 个图标、8 张完整 UI 效果图、2 张本地源图集。
- 已新增托管命令 `check-ui-art` 和 `reimport-ui-art`。
- `reimport-ui-art` 通过，Unity 日志显示 `OneGame UI art sprites reimported: 73`，未发现致命错误。

截至 2026-04-29 21:35，已生成第二批 P0 UI 图像资源：

- 新增 88 个 P0 业务 UI PNG。
- 新增 58 个 P0 图标 PNG。
- 新增 10 张 P0 完整 UI 效果图。
- 新增 3 张 P0 源图集。
- 新增 `OG_UIArtP0Manifest.json`。
- `check-ui-art` 通过。
- `reimport-ui-art` 通过，Unity 日志显示 `OneGame UI art sprites reimported: 232`，未发现致命错误。

截至 2026-04-29 21:45，已生成 UI 预览场景和第一批 P0 UI 组件 Prefab：

- 新增 `OGUIPrototypeGenerator.cs`。
- 新增托管命令 `generate-ui-preview` 和 `validate-ui-preview`。
- 已生成 `Assets/Gameplay/OneGamePrototype/UI/Scenes/OG_UIArtPreview.unity`。
- 已生成 8 个 P0 UI 组件 Prefab：`WorldPanelBase`、`Button`、`IconButton`、`TabButton`、`ItemSlot`、`StatusBar`、`QuestCard`、`ConfirmDialog`。
- 已生成 `Assets/Gameplay/OneGamePrototype/Data/OG_UIPrototypeReport.md`。
- `validate-ui-preview` 通过，报告显示 Canvas 6、Image 469、错误 0、警告 0。

截至 2026-04-29 23:53，已完成灰盒场景和 UI 中文 TMP 字体基线：

- 使用用户放入工程的字体：`Assets/Gameplay/Font/HYQiHei_55S.ttf`。
- 自动生成 TMP 字体资源：`Assets/Gameplay/OneGamePrototype/Resources/OG_TMP_HYQiHei.asset`。
- 新增 `OGTMPFontProvider.cs` 和 `OGTMPFontAssetUtility.cs`，供运行时和 Editor 统一取用 OneGame 中文 TMP 字体。
- 灰盒场景中的可见标牌、NPC 名称、传送门、资源点、怪物、道具、提示文案已切换为中文。
- `OGPrototypeLabel` 已从旧 `TextMesh` 切换为 `TextMeshPro`。
- UI 预览场景和 8 个 P0 UI 组件 Prefab 已从 `UnityEngine.UI.Text` 切换为 `TextMeshProUGUI`。
- `validate-greybox` 通过，9 个场景 TMP Text 数量分别为 33 / 38 / 21 / 72 / 47 / 16 / 16 / 24 / 36，Legacy TextMesh 均为 0。
- `validate-ui-preview` 通过，UI 预览场景 TMP Text 数量为 245，Legacy UI Text 数量为 0。
- 旧文本组件扫描通过：`Assets/Gameplay/OneGamePrototype/Scenes` 和 `Assets/Gameplay/OneGamePrototype/UI` 未扫到旧 `TextMesh` / `UnityEngine.UI.Text` 标记。
- `validate-route` 通过，路线错误 0、警告 0。

截至 2026-04-30 10:06，已新增运行时烟测并验证 Unity Console 39 条运行时报错修复：

- 新增 `OGPrototypeRuntimeSmokeValidator.cs`。
- 新增托管命令：`Tools/UnityOps/unity_managed.sh validate-runtime-smoke`。
- `OGResourceNode.cs` 已跳过 TMP 标牌 Renderer，只对支持 `_Color` 或 `_BaseColor` 的普通 Renderer 做采集变色。
- `OGSceneSpawnResolver.cs` 已补齐 BNG 桌面模拟器需要的 `LeftHandAnchor`、`RightHandAnchor`、`LeftControllerAnchor`、`RightControllerAnchor` 等命名锚点。
- 运行时烟测报告：`Assets/Gameplay/OneGamePrototype/Data/OG_RuntimeSmokeReport.md`。
- 当前验证结果：9 个场景、103 个资源点、9 次 VREmulator 检查，错误 0、警告 0。
- `validate-greybox` 和 `validate-route` 同步通过，日志未发现 fatal error。

## 7. 必须停止询问的情况

出现以下情况时，Codex 必须暂停并询问用户：

- 需要删除用户手工制作的美术资源、场景或 Prefab。
- 需要修改 BNG Framework、PICO SDK、Packages 或 ProjectSettings 中高风险配置。
- 需要升级 Unity 版本、替换渲染管线或新增大型插件。
- 需要接入真多人联网、账号、数据库、支付或服务器。
- 需要大规模重写已确认策划方向。
- 同一个 Unity 错误经过三轮不同修复仍无法解决。
- 需要用户判断 VR 舒适度、交互手感、美术风格或镜头体验。

## 8. 用户需要配合的最小事项

正常托管时，用户只需要：

- 当 Codex 要跑 batchmode 时，关闭同一个 Unity 工程。
- 当需要头显验证时，提供设备可用状态或体验反馈。
- 当出现美术风格、舒适度、玩法取舍时，给出最终判断。

除此之外，生成、检查、日志读取、文档同步和反复修正都由 Codex 执行。

## 9. 后续建议

下一步建议继续做：

1. Unity 灰盒原型首轮 VR 路线验证。
2. 静态检查每个场景的关键对象结构。
3. 根据首轮问题修正生成器。
4. 形成 `1.0 开发里程碑与验收清单`。

我的建议：

- 短期内不要急着替换美术。
- 先让灰盒能稳定跑完第一小时体验。
- 等核心闭环稳定后，再分批替换家园、新手村、森林、副本和怪物美术。
