using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGDungeonController : MonoBehaviour {
            public string dungeonId;
            public GameObject rewardChest;
            public string completionFlag;
            bool completed;

            void Update() {
                if (completed) {
                    return;
                }

                var enemies = GetComponentsInChildren<OGEnemyAI>(true);
                foreach (var enemy in enemies) {
                    if (enemy.gameObject.activeInHierarchy) {
                        return;
                    }
                }

                completed = true;
                if (rewardChest != null) {
                    rewardChest.SetActive(true);
                }

                if (!string.IsNullOrEmpty(completionFlag)) {
                    OGGameState.Require().UnlockFlag(completionFlag);
                }

                OGGameState.Require().Log("副本完成：" + dungeonId);
            }
        }

}
