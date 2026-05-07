using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGVendor : OGInteractable {
            public string soldItemId = "food_berry";
            public string soldItemName = "浆果食物";
            public int price = 8;
            public int sellCount = 1;

            public override void Interact(GameObject actor) {
                var state = OGGameState.Require();
                if (state.SpendGold(price)) {
                    state.AddItem(soldItemId, soldItemName, sellCount);
                    state.Log(displayName + " 售出：" + soldItemName);
                }
            }
        }

}
