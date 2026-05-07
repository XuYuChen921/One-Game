using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGQuestGiver : MonoBehaviour {
            public string questId;
            public string requiredItemId;
            public int requiredItemCount = 1;
            public int rewardGold = 10;
            public string rewardItemId;
            public string rewardItemName;
            public int rewardItemCount = 1;

            public void HandleQuest() {
                var state = OGGameState.Require();
                if (string.IsNullOrEmpty(questId)) {
                    return;
                }

                if (!string.IsNullOrEmpty(requiredItemId) && state.HasItem(requiredItemId, requiredItemCount)) {
                    state.RemoveItem(requiredItemId, requiredItemCount);
                    GiveReward(state);
                    state.CompleteQuest(questId);
                    var memory = GetComponent<OGNpcMemory>();
                    if (memory != null) {
                        memory.RememberQuestCompleted(questId);
                    }
                    return;
                }

                if (!state.IsQuestCompleted(questId)) {
                    state.StartQuest(questId);
                }
            }

            void GiveReward(OGGameState state) {
                if (rewardGold > 0) {
                    state.AddGold(rewardGold);
                }

                if (!string.IsNullOrEmpty(rewardItemId)) {
                    state.AddItem(rewardItemId, rewardItemName, rewardItemCount);
                }
            }
        }

}
