using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGDialogue : MonoBehaviour {
            [TextArea] public string[] lines;

            public string GetLine(int index) {
                if (lines == null || lines.Length == 0) {
                    return "暂无对话。";
                }

                return lines[Mathf.Abs(index) % lines.Length];
            }
        }

}
