using UnityEngine;

namespace OneGamePrototype {

    public class OGNpcMemory : MonoBehaviour {
        public string npcId = "npc";
        public string relationName = "关系";

        public void Remember(string memoryId, string description) {
            if (string.IsNullOrEmpty(memoryId)) {
                return;
            }

            var state = OGGameState.Require();
            string flag = FlagFor(memoryId);
            if (state.data.flags.Contains(flag)) {
                return;
            }

            state.data.flags.Add(flag);
            state.Log(relationName + "记住了：" + description);
            state.Save();
        }

        public string BuildSummary() {
            var state = OGGameState.Current;
            if (state == null) {
                return relationName + "：尚无记录";
            }

            int count = 0;
            string prefix = FlagPrefix();
            for (int i = 0; i < state.data.flags.Count; i++) {
                if (state.data.flags[i].StartsWith(prefix)) {
                    count++;
                }
            }

            if (count <= 0) {
                return relationName + "：初识";
            }

            if (count == 1) {
                return relationName + "：有印象";
            }

            if (count == 2) {
                return relationName + "：信任提升";
            }

            return relationName + "：可靠开拓者";
        }

        public void RememberQuestCompleted(string questId) {
            Remember("quest_" + questId, "按时完成委托 " + OGTextCatalog.QuestName(questId));
        }

        string FlagFor(string memoryId) {
            return FlagPrefix() + memoryId;
        }

        string FlagPrefix() {
            return "npc_memory_" + npcId + "_";
        }
    }
}
