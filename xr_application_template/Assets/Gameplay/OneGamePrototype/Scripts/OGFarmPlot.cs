using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGFarmPlot : OGInteractable {
            public string cropItemId = "food_berry";
            public string cropItemName = "浆果食物";
            public float growSeconds = 15f;
            public bool planted;
            public bool ready;

            public override void Interact(GameObject actor) {
                var state = OGGameState.Require();
                if (!planted) {
                    planted = true;
                    ready = false;
                    state.Log("已播种。");
                    Invoke(nameof(MarkReady), growSeconds);
                    return;
                }

                if (ready) {
                    state.AddItem(cropItemId, cropItemName, 2, 10);
                    planted = false;
                    ready = false;
                }
                else {
                    state.Log("作物生长中。");
                }
            }

            void MarkReady() {
                ready = true;
                OGGameState.Require().Log("作物成熟了。");
            }
        }

}
