using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGMysticBook : OGInteractable {
            public GameObject pageRoot;

            public override void Interact(GameObject actor) {
                if (pageRoot != null) {
                    pageRoot.SetActive(!pageRoot.activeSelf);
                }

                var state = OGGameState.Require();
                state.Log("神秘书本：生命 " + Mathf.RoundToInt(state.data.health) + " / 金币 " + state.data.gold);
            }
        }

}
