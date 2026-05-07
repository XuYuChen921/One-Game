using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGNpcActor : OGInteractable {
            int dialogueIndex;

            public override void Interact(GameObject actor) {
                var dialogue = GetComponent<OGDialogue>();
                if (dialogue != null) {
                    string line = dialogue.GetLine(dialogueIndex++);
                    OGGameState.Require().Log(displayName + "：" + line);
                    var hud = FindObjectOfType<OGPrototypeHUD>(true);
                    if (hud != null) {
                        hud.ShowDialogue(displayName, line);
                    }
                }

                var quest = GetComponent<OGQuestGiver>();
                if (quest != null) {
                    quest.HandleQuest();
                }

                var memory = GetComponent<OGNpcMemory>();
                if (memory != null) {
                    OGGameState.Require().Log(memory.BuildSummary());
                }
            }
        }

}
