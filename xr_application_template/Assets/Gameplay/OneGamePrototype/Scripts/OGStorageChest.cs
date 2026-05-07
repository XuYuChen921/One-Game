using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGStorageChest : OGInteractable {
            public override void Interact(GameObject actor) {
                var state = OGGameState.Require();
                state.AddItem("wood", "木材", 3, 20);
                state.AddItem("stone", "石头", 3, 20);
                state.AddItem("food_berry", "浆果食物", 2, 10);
                state.Log("储物箱补充了基础材料。");
            }
        }

}
