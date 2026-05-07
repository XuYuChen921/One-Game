using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGPrototypeFlowGuide : MonoBehaviour {
        public float reminderSeconds = 35f;
        float nextReminderTime;

        void Start() {
            nextReminderTime = Time.time + 1f;
        }

        void Update() {
            if (Time.time < nextReminderTime) {
                return;
            }

            nextReminderTime = Time.time + reminderSeconds;
            var state = OGGameState.Require();
            state.Log(GoalFor(SceneManager.GetActiveScene().name, state));
        }

        string GoalFor(string sceneName, OGGameState state) {
            switch (sceneName) {
                case "OG_00_TutorialTraining":
                    return "白模目标：移动、背包、生存、工具、武器、模拟战、初始选择，然后站上传送点确认去家园。";
                case "OG_01_HomeMeadow":
                    return "白模目标：确认锚点，吃喝，采集木石草药，打开储物箱，使用工作台，再前往新手村。";
                case "OG_02_NewbieVillage":
                    return "白模目标：登记、交易、看 10 条新手委托，领取农田/畜栏方向，再去森林或矿道。";
                case "OG_03_DawnwindForest":
                    return "白模目标：采集草药，清理林口蛛网，战斗或驯服幼狼，进入三个副本入口测试。";
                case "OG_04_BlackstoneMine":
                    return "白模目标：采矿，稳定裂纹事件，击败矿兽，进入黑石深层。";
                case "OG_Dungeon_SpiderCave":
                    return "白模目标：推进三间房，击败毒蛛 Boss，领取奖励箱后从出口返回森林。";
                case "OG_Dungeon_WolfDen":
                    return "白模目标：推进三间房，击败狼穴 Boss，领取奖励箱后从出口返回森林。";
                case "OG_Dungeon_GuardianOutpost":
                    return "白模目标：推进四间房，查看残影台和裂纹，击败守护者构装体。";
                case "OG_Dungeon_BlackstoneDeep":
                    return "白模目标：推进五间房，采集深层矿脉，击败机关 Boss，拾取锚点残片记录。";
                default:
                    return "白模目标：按场景标牌完成当前核心交互。";
            }
        }
    }
}
