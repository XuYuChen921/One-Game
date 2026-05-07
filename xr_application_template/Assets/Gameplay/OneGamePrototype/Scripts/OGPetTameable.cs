using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGPetTameable : OGInteractable {
            public string requiredItemId = "contract_stone";
            public float tameHealthRatio = 0.35f;
            public string petName = "已驯服宠物";

            public override void Interact(GameObject actor) {
                var health = GetComponent<OGHealth>();
                if (health != null && health.currentHealth / health.maxHealth > tameHealthRatio) {
                    OGGameState.Require().Log("需要先削弱目标才能驯服。");
                    return;
                }

                var state = OGGameState.Require();
                if (!state.RemoveItem(requiredItemId, 1)) {
                    state.Log("需要契约石。");
                    return;
                }

                var enemy = GetComponent<OGEnemyAI>();
                if (enemy != null) {
                    enemy.enabled = false;
                }

                var companion = GetComponent<OGPetCompanion>();
                if (companion == null) {
                    companion = gameObject.AddComponent<OGPetCompanion>();
                }

                companion.petName = petName;
                state.UnlockFlag("pet_first_companion");
                state.Log("宠物驯服成功：" + petName);
            }
        }

}
