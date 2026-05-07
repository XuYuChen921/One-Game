using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public static class OGPrototypeSaveService {
            public static string SavePath {
                get { return Path.Combine(Application.persistentDataPath, "onegame_prototype_save.json"); }
            }

            public static void Save(OGSaveData data) {
                data.currentScene = SceneManager.GetActiveScene().name;
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            }

            public static OGSaveData Load() {
                if (!File.Exists(SavePath)) {
                    return new OGSaveData();
                }

                try {
                    return JsonUtility.FromJson<OGSaveData>(File.ReadAllText(SavePath));
                }
                catch {
                    return new OGSaveData();
                }
            }
        }

}
