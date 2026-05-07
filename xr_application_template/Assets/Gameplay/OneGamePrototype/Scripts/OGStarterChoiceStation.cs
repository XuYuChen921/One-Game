using UnityEngine;

namespace OneGamePrototype {

    public class OGStarterChoiceStation : OGInteractable {
        public string choiceId;
        public string choiceName;
        public bool isWeaponChoice = true;
        public int maxWeaponChoices = 2;
        public int maxToolChoices = 5;
        public string grantedItemId;
        public int grantedItemCount = 1;

        public override void Interact(GameObject actor) {
            var state = OGGameState.Require();
            string prefix = isWeaponChoice ? "starter_weapon_" : "starter_tool_";
            int selected = CountFlags(state, prefix);
            int limit = isWeaponChoice ? maxWeaponChoices : maxToolChoices;
            string flag = prefix + choiceId;

            if (state.data.flags.Contains(flag)) {
                state.Log(choiceName + " 已选择。");
                return;
            }

            if (selected >= limit) {
                state.Log((isWeaponChoice ? "初始武器" : "初始道具") + "已达到选择上限。");
                return;
            }

            state.UnlockFlag(flag);
            if (!string.IsNullOrEmpty(grantedItemId)) {
                state.AddItem(grantedItemId, string.IsNullOrEmpty(choiceName) ? OGTextCatalog.ItemName(grantedItemId) : choiceName, Mathf.Max(1, grantedItemCount));
            }

            selected++;
            state.Log("已选择：" + choiceName + "（" + selected + "/" + limit + "）");
        }

        int CountFlags(OGGameState state, string prefix) {
            int count = 0;
            foreach (var flag in state.data.flags) {
                if (!string.IsNullOrEmpty(flag) && flag.StartsWith(prefix)) {
                    count++;
                }
            }

            return count;
        }
    }
}
