using UnityEngine;

namespace OneGamePrototype {

    public class OGProgressMarker : OGInteractable {
        public string flagId;
        public string questId;
        [TextArea] public string completionMessage;
        public string rewardItemId;
        public string rewardItemName;
        public int rewardItemCount;
        public int rewardGold;
        public bool completeQuest;
        public bool oneShot = true;
        bool used;

        public override void Interact(GameObject actor) {
            if (oneShot && used) {
                OGGameState.Require().Log(displayName + " 已记录。");
                return;
            }

            used = true;
            var state = OGGameState.Require();
            if (!string.IsNullOrEmpty(flagId)) {
                state.UnlockFlag(flagId);
            }

            if (!string.IsNullOrEmpty(questId)) {
                if (completeQuest) {
                    state.CompleteQuest(questId);
                }
                else {
                    state.StartQuest(questId);
                }
            }

            if (rewardGold > 0) {
                state.AddGold(rewardGold);
            }

            if (!string.IsNullOrEmpty(rewardItemId) && rewardItemCount > 0) {
                state.AddItem(rewardItemId, string.IsNullOrEmpty(rewardItemName) ? OGTextCatalog.ItemName(rewardItemId) : rewardItemName, rewardItemCount);
            }

            state.Log(string.IsNullOrEmpty(completionMessage) ? displayName + " 已完成。" : completionMessage);
        }
    }
}
