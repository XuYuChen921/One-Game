using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGDoorInteractable : OGInteractable {
            public bool opened;
            public Vector3 closedEuler;
            public Vector3 openedEuler = new Vector3(0f, 90f, 0f);

            void Start() {
                closedEuler = transform.localEulerAngles;
            }

            public override void Interact(GameObject actor) {
                opened = !opened;
                transform.localEulerAngles = opened ? closedEuler + openedEuler : closedEuler;
                OGGameState.Require().Log(displayName + (opened ? " 已打开" : " 已关闭"));
            }
        }

}
