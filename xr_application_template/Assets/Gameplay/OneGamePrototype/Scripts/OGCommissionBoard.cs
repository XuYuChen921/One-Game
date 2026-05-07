using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGCommissionBoard : OGInteractable {
            public string commissionId = "daily_gathering";
            public string requiredItemId = "wood";
            public int requiredItemCount = 3;
            public int rewardGold = 25;
            public string rewardItemId;
            public string rewardItemName;
            public int rewardItemCount = 1;

            public override void Interact(GameObject actor) {
                var state = OGGameState.Require();
                bool hasRequirement = string.IsNullOrEmpty(requiredItemId) || requiredItemCount <= 0 || state.HasItem(requiredItemId, requiredItemCount);
                if (hasRequirement) {
                    if (!string.IsNullOrEmpty(requiredItemId) && requiredItemCount > 0) {
                        state.RemoveItem(requiredItemId, requiredItemCount);
                    }

                    if (rewardGold > 0) {
                        state.AddGold(rewardGold);
                    }
                    if (!string.IsNullOrEmpty(rewardItemId) && rewardItemCount > 0) {
                        state.AddItem(rewardItemId, string.IsNullOrEmpty(rewardItemName) ? OGTextCatalog.ItemName(rewardItemId) : rewardItemName, rewardItemCount);
                    }

                    state.CompleteQuest(commissionId);
                }
                else {
                    state.StartQuest(commissionId);
                    state.Log("委托需要 " + requiredItemCount + " 份 " + OGTextCatalog.ItemName(requiredItemId));
                }
            }
        }

}
