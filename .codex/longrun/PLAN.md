# Plan

Status values: `pending`, `in_progress`, `done`, `blocked`.

| Status | Milestone | Acceptance Criteria | Validation |
| --- | --- | --- | --- |
| done | 初始化长跑协议 | `.codex/longrun` 核心文件存在，目标、计划、验证和停止规则可读 | `ls .codex/longrun` |
| done | 守护者碎片和残页寄售推荐价算法 | 新增专题文档，更新 00/09/05/42/48/43 等相关引用，下一轮问题顺延 | `rg "守护者碎片和残页寄售推荐价算法|53_" Docs`; `wc -l Docs/53_*.md` |
| done | 冒险团仓库格子最终美术规格 | 新增或更新对应专题文档，收口 09 中的待办 | `rg "冒险团仓库格子最终美术规格" Docs` |
| done | 黑石矿道事件公告牌最终美术稿 | 新增或更新对应专题文档，收口公告牌最终美术待办 | `rg "黑石矿道事件公告牌最终美术稿" Docs` |
| done | 语音设置页面最终 UI | 新增或更新对应专题文档，和 51 号语音规则互相引用 | `rg "语音设置页面最终 UI" Docs` |
| done | 校准脉冲机关挂点细化 | 基于 47/52 补具体场景挂点和白名单落点 | `rg "校准脉冲机关挂点" Docs` |
| done | 事件凭证相关材料寄售推荐价算法 | 新增专题文档，补齐事件凭证、兑换券、事件材料包的市场推荐价、冷启动和防刷规则 | `rg "事件凭证相关材料寄售推荐价算法" Docs` |
| done | 团内委托失败取消和结算规则 | 新增专题文档，补齐团内委托取消权限、失败分类、托管、补偿、贡献和日志规则 | `rg "团内委托失败取消和结算规则" Docs` |
| done | 神秘书本事件页最终 UI 排版 | 新增专题文档，补齐区域事件页入口、活跃中布局、结束记录、市场观察摘要和 VR 书页交互 | `rg "神秘书本事件页最终 UI 排版" Docs` |
| done | 裂纹路标光纹具体贴图 | 新增专题文档，补齐矿道内路标贴图类型、状态变体、舒适模式、资源拆分和事件页联动 | `rg "裂纹路标光纹具体贴图" Docs` |
| done | 低频矿震和神秘书本轻响最终音效资源 | 新增专题文档，补齐区域事件音效资源拆分、触发优先级、空间化、震动和舒适模式 | `rg "低频矿震和神秘书本轻响最终音效资源" Docs` |
| done | 团内委托多团协作临时区最终规则 | 新增专题文档，补齐多冒险团协作的适用任务、临时区、临时箱、权限、贡献结算和争议处理 | `rg "团内委托多团协作临时区最终规则" Docs` |
| done | 团长长期离线转让和委托管理转移规则 | 新增专题文档，补齐团长离线提醒、交接候选、投票、仓库资金保护、委托接管和回归处理 | `rg "团长长期离线转让和委托管理转移规则" Docs` |
| done | 神秘书本事件页图标最终美术稿 | 新增专题文档，补齐区域事件页入口、状态徽标、委托类型、市场摘要和提示强度图标规范 | `rg "神秘书本事件页图标最终美术稿" Docs` |
| done | 裂纹路标引擎内最终点位坐标 | 新增专题文档，补齐黑石矿道路标点位编号、字段、状态启用、个人追踪和验收规则 | `rg "裂纹路标引擎内最终点位坐标" Docs` |
| done | 其他区域事件的路标视觉语言扩展 | 新增专题文档，补齐晨风森林、冰原、沙漠、山脉等区域事件路标视觉模板和复用规则 | `rg "其他区域事件的路标视觉语言扩展" Docs` |
| done | 协作登记板 UI 美术样式 | 新增专题文档，补齐多团协作登记板场景、布局、状态标签、临时箱入口和 VR 信息密度规则 | `rg "协作登记板 UI 美术样式" Docs` |
| done | 团长交接相关 NPC 仲裁文案 | 新增专题文档，补齐冒险团工会仲裁员身份、提醒、临时接管、正式交接、回归、申诉和归档文案 | `rg "团长交接相关 NPC 仲裁文案" Docs` |
| done | 神秘书本左手手背图标视觉样式 | 新增专题文档，补齐左手光书印记形态、状态、亮度、误触防护、动效、音效和装备适配 | `rg "神秘书本左手手背图标视觉样式" Docs` |
| done | 每类短期委托的 NPC 台词和地图点位 | 新增专题文档，补齐黑石矿道 6 类短期委托的接取/进行/完成/失败台词和外围/中段/深层地图挂点 | `rg "每类短期委托的 NPC 台词和地图点位" Docs` |
| done | 晨风森林第一批区域事件路标点位表 | 新增专题文档，补齐晨风森林 `CF_Local` 点位、树皮裂痕/叶脉/孢子路标、主线和区域事件追踪强化 | `rg "晨风森林第一批区域事件路标点位表" Docs` |
| done | 协作登记板实体模型最终尺寸图 | 新增专题文档，补齐协作登记板实体尺寸、构件比例、摆放高度、交互距离、临时箱模型和 LOD 规格 | `rg "协作登记板实体模型最终尺寸图" Docs` |
| done | 团内委托发布 UI 的最终按钮布局 | 新增专题文档，补齐团内委托发布入口、分步流程、按钮尺寸、奖励托管、预览卡和撤回确认 | `rg "团内委托发布 UI 的最终按钮布局" Docs` |
| done | 神秘书本固定抓握和关闭的具体交互反馈 | 新增专题文档，补齐神秘书本抓握、悬浮固定、关闭、强制收起、音效震动、隐私和舒适模式 | `rg "神秘书本固定抓握和关闭的具体交互反馈" Docs` |
| done | 七号观测残响短记录的触发点位 | 新增专题文档，补齐七号观测残响短记录的触发场景、路标绑定、语音触发、档案回看和真相边界 | `rg "七号观测残响短记录的触发点位" Docs` |
| done | 霜脊冰原第一批区域事件路标点位表 | 新增专题文档，补齐霜脊冰原 `FI_Local` 点位、冰原视觉语言、寒冷风险提示、生活资源点和舒适模式 | `rg "霜脊冰原第一批区域事件路标点位表" Docs` |
| done | 多团协作频道语音和标记细节 | 新增专题文档，补齐多团协作语音频道、临时协作频道、空间标记、权限、防骚扰和归档日志规则 | `rg "多团协作频道语音和标记细节" Docs` |
| done | 团内委托争议仲裁 NPC 文案 | 新增专题文档，补齐委托争议入口、仲裁员称呼、冻结返还、补充材料、申诉和主团 / 协作团文案 | `rg "团内委托争议仲裁 NPC 文案" Docs` |
| done | 神秘书本线索串联具体动画和音效 | 新增专题文档，补齐线索串联触发时机、书页动画、音效、舒适模式、回放和多人提示边界 | `rg "神秘书本线索串联具体动画和音效" Docs` |
| done | 团内委托与冒险团仓库维护费的长期经济压力 | 新增专题文档，补齐维护费来源、欠费限制、小团保护、扩容成本、手续费边界、争议费用和管理 UI 提示 | `rg "团内委托与冒险团仓库维护费的长期经济压力" Docs` |
| done | 赤沙荒漠第一批区域事件路标点位表 | 新增专题文档，补齐赤沙荒漠区域事件主题、`RS_Local` 点位、路标视觉语言、昼夜风险、生活参与和舒适模式 | `rg "赤沙荒漠第一批区域事件路标点位表" Docs` |
| done | 灰岩山脉 / 峡谷第一批区域事件路标点位表 | 新增专题文档，补齐灰岩山脉 / 峡谷区域事件主题、`GR_Local` 点位、垂直空间路标、高度差提示、生活参与和舒适模式 | `rg "灰岩山脉 / 峡谷第一批区域事件路标点位表" Docs` |
| done | 高价值争议的具体金币阈值 | 新增专题文档，补齐普通 / 高价值 / 重大争议金币区间、物品估值、保护性冻结、争议信用和 UI 原因提示 | `rg "高价值争议的具体金币阈值" Docs` |
| done | 第一批世界真相线索串联条件 | 新增专题文档，补齐第一批线索组、完成度阈值、真相首次显影、个人见证、串联奖励和 UI 缺口提示 | `rg "第一批世界真相线索串联条件" Docs` |
| done | 仓库扩容图纸来源 | 新增专题文档，补齐扩容图纸分级、低中高阶来源、交易边界、材料时间、维护费影响和新团保护 | `rg "仓库扩容图纸来源" Docs` |
| done | 赤沙荒漠区域事件短期委托 NPC 台词 | 新增专题文档，补齐赤沙荒漠短期委托发布 NPC、接取 / 进行 / 完成 / 失败台词、昼夜变体、奖励表达和怪物求生伏笔 | `rg "赤沙荒漠区域事件短期委托 NPC 台词" Docs` |
| blocked | 灰岩区域事件短期委托 NPC 台词 | 用户要求先评估 1.0 是否可上线；该细项转入后续版本内容池，不再阻塞 1.0 | `rg "灰岩区域事件短期委托 NPC 台词" Docs` |
| done | 1.0 版本范围冻结与上线评估 | 新增专题文档，确认当前策划案可支撑 1.0 范围冻结，并把继续详细补全改为制作型策划 | `wc -l Docs/88_1.0版本范围冻结与上线评估.md` |
| done | 1.0 后续版本概括路线图 | 新增专题文档，按 1.0、1.1、1.2、1.3、1.4、1.5、2.0 规划后续方向和内容池 | `wc -l Docs/89_1.0后续版本概括路线图.md` |
| done | Unity 灰盒原型元素模型与组件规格 | 新增 90 号文档，定义基础体、颜色、尺寸、脚本和组件挂载规则 | `wc -l Docs/90_Unity灰盒原型元素模型与组件规格.md` |
| done | Unity 灰盒原型场景清单与生成器规格 | 新增 91 号文档，定义 9 个场景、生成目录、菜单入口和验收标准 | `wc -l Docs/91_Unity灰盒原型场景清单与生成器规格.md` |
| done | Unity 灰盒原型生成器代码 | 在 `xr_application_template` 中新增 OneGamePrototype 运行时脚本和 Editor 生成器 | `rg "Generate 1.0 Greybox|class OGGameState" xr_application_template/Assets/Gameplay/OneGamePrototype` |
| done | Unity 长期托管执行协议 | 新增 92 号文档和 `Tools/UnityOps/unity_managed.sh`，明确 Codex 可托管范围、停止规则和验证命令 | `Tools/UnityOps/unity_managed.sh check-greybox`; `wc -l Docs/92_Unity长期托管执行协议.md` |
| done | Unity 灰盒自动验证器 | 新增 `OGPrototypeGreyboxValidator` 和 `validate-greybox` 托管命令；拆分运行时脚本为每个类型一个文件，重新生成场景并通过结构验证 | `Tools/UnityOps/unity_managed.sh validate-greybox` |
| done | Unity 灰盒路线验证器 | 新增 `OGPrototypeRouteValidator` 和 `validate-route` 托管命令；补充 `ForestReturn` / `MineReturn` 返回出生点；验证第一小时路线和第二章入口路线 | `Tools/UnityOps/unity_managed.sh validate-route` |
| done | Unity UI 图像资源和 Sprite 导入 | 新增 UI 图像生成管线、94 号缺口表和第二批 P0 图像资源；Unity Sprite 导入通过 | `Tools/UnityOps/unity_managed.sh reimport-ui-art`; `Tools/UnityOps/unity_managed.sh check-ui-art` |
| done | Unity UI 预览场景与 P0 组件 Prefab | 新增 `OGUIPrototypeGenerator`、`generate-ui-preview`、`validate-ui-preview`；生成 UI 预览场景和 8 个 P0 组件 Prefab | `Tools/UnityOps/unity_managed.sh generate-ui-preview`; `Tools/UnityOps/unity_managed.sh validate-ui-preview` |
| done | Unity 场景和 UI 中文 TMP 字体基线 | 新增 OneGame TMP 字体生成/读取工具；灰盒标牌和 P0 UI 文本改为中文 TMP；灰盒、UI、路线验证均通过 | `Tools/UnityOps/unity_managed.sh validate-greybox`; `Tools/UnityOps/unity_managed.sh validate-ui-preview`; `Tools/UnityOps/unity_managed.sh validate-route` |
| in_progress | Unity 灰盒原型首轮 VR 路线验证 | 自动结构验证和路线链路验证已通过；下一步可进入 Play Mode / 头显手感验证，或先整理 1.0 开发里程碑与验收清单 | `Tools/UnityOps/unity_managed.sh validate-greybox`; `Tools/UnityOps/unity_managed.sh validate-route`; 头显实机反馈 |
| pending | Unity 页面级 P0 UI Prefab 组装 | 用现有 P0 组件 Prefab 组装神秘书本、背包、对话、商店、交易、委托等页面级 Prefab，并先使用假数据 | `rg "Unity 页面级 P0 UI Prefab 组装" Docs/09_后续待策划问题清单.md` |
| pending | 1.0 开发里程碑与验收清单 | 灰盒首轮验证后，把结果转为制作阶段、核心原型、垂直切片、测试和上线验收标准 | `rg "1.0 开发里程碑与验收清单" Docs/09_后续待策划问题清单.md` |

Planning rules:

- 每次只推进一个专题，避免把多个系统混在同一文档。
- 每个专题完成后必须更新索引、后续问题清单和关联主文档。
- 如果新增文档，沿用现有编号、标题、状态、更新时间、关联文档、核心结论、后续待细化结构。
- 下一轮问题必须带“我的建议”，方便用户继续直接确认或调整。
