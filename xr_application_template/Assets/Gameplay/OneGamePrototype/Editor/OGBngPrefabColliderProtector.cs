using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype.EditorTools {

    public static class OGBngPrefabColliderProtector {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string ReportPath = DataPath + "/OG_BNGColliderProtectionReport.md";
        const string BngFrameworkPath = "Assets/BNG Framework/";

        static readonly string[] SceneNames = {
            "OG_00_TutorialTraining",
            "OG_01_HomeMeadow",
            "OG_02_NewbieVillage",
            "OG_03_DawnwindForest",
            "OG_04_BlackstoneMine",
            "OG_Dungeon_SpiderCave",
            "OG_Dungeon_WolfDen",
            "OG_Dungeon_GuardianOutpost",
            "OG_Dungeon_BlackstoneDeep"
        };

        [MenuItem("OneGame/Prototype/Protect BNG Prefab Colliders")]
        public static void ProtectBngPrefabCollidersMenu() {
            var result = ProtectBngPrefabColliders();
            if (result.Errors > 0) {
                Debug.LogError("OneGame BNG collider protection failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame BNG collider protection finished. See " + ReportPath);
            }
        }

        public static void ProtectBngPrefabCollidersBatch() {
            var result = ProtectBngPrefabColliders();
            if (result.Errors > 0) {
                throw new Exception("OneGame BNG collider protection failed with " + result.Errors + " errors. See " + ReportPath);
            }
        }

        public static bool IsBngFrameworkPrefabInstance(GameObject go) {
            if (go == null) {
                return false;
            }

            var current = go.transform;
            while (current != null) {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(current.gameObject);
                string path = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
                if (IsBngFrameworkPath(path)) {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        static ProtectionResult ProtectBngPrefabColliders() {
            Directory.CreateDirectory(DataPath);

            var result = new ProtectionResult();
            var report = new StringBuilder();
            report.AppendLine("# OneGame BNG Collider Protection Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();
            report.AppendLine("Rule: BNG Framework prefab instance colliders are restored to prefab values and skipped by OneGame collider normalization.");
            report.AppendLine();

            foreach (string sceneName in SceneNames) {
                ProtectScene(sceneName, result, report);
            }

            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.Errors);
            report.AppendLine("- Scenes checked: " + result.ScenesChecked);
            report.AppendLine("- BNG prefab objects checked: " + result.BngObjectsChecked);
            report.AppendLine("- Collider property overrides reverted: " + result.ColliderPropertyOverridesReverted);
            report.AppendLine("- Added collider overrides removed: " + result.AddedColliderOverridesRemoved);
            report.AppendLine("- Removed prefab collider overrides restored: " + result.RemovedPrefabCollidersRestored);
            report.AppendLine();

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();
            return result;
        }

        static void ProtectScene(string sceneName, ProtectionResult result, StringBuilder report) {
            result.ScenesChecked++;
            report.AppendLine("## " + sceneName);
            report.AppendLine();

            string scenePath = ScenesPath + "/" + sceneName + ".unity";
            if (!File.Exists(scenePath)) {
                result.Errors++;
                report.AppendLine("- ERROR: scene file missing: `" + scenePath + "`.");
                report.AppendLine();
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) {
                result.Errors++;
                report.AppendLine("- ERROR: scene could not be opened: `" + scenePath + "`.");
                report.AppendLine();
                return;
            }

            int sceneBngObjects = 0;
            int scenePropertyReverts = 0;
            int sceneAddedRemoved = 0;
            int sceneRemovedRestored = 0;

            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true)) {
                    if (transform == null || !IsBngFrameworkPrefabInstance(transform.gameObject)) {
                        continue;
                    }

                    sceneBngObjects++;
                    result.BngObjectsChecked++;
                    sceneAddedRemoved += RevertAddedColliderOverrides(transform.gameObject, report);
                    sceneRemovedRestored += RevertRemovedPrefabColliderOverrides(transform.gameObject, report);

                    foreach (var collider in transform.GetComponents<Collider>()) {
                        if (collider == null) {
                            continue;
                        }

                        var source = PrefabUtility.GetCorrespondingObjectFromSource(collider);
                        if (source == null) {
                            continue;
                        }

                        var modifications = PrefabUtility.GetPropertyModifications(collider);
                        if (modifications == null || modifications.Length == 0) {
                            continue;
                        }

                        PrefabUtility.RevertObjectOverride(collider, InteractionMode.AutomatedAction);
                        scenePropertyReverts++;
                    }
                }
            }

            result.ColliderPropertyOverridesReverted += scenePropertyReverts;
            result.AddedColliderOverridesRemoved += sceneAddedRemoved;
            result.RemovedPrefabCollidersRestored += sceneRemovedRestored;

            if (scenePropertyReverts > 0 || sceneAddedRemoved > 0 || sceneRemovedRestored > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            report.AppendLine("- BNG prefab objects checked: " + sceneBngObjects);
            report.AppendLine("- Collider property overrides reverted: " + scenePropertyReverts);
            report.AppendLine("- Added collider overrides removed: " + sceneAddedRemoved);
            report.AppendLine("- Removed prefab collider overrides restored: " + sceneRemovedRestored);
            report.AppendLine();
        }

        static int RevertAddedColliderOverrides(GameObject go, StringBuilder report) {
            var method = typeof(PrefabUtility).GetMethod("GetAddedComponents", new[] { typeof(GameObject) });
            var revertMethod = typeof(PrefabUtility).GetMethod("RevertAddedComponent", new[] { typeof(Component), typeof(InteractionMode) });
            if (method == null || revertMethod == null) {
                return 0;
            }

            var addedComponents = method.Invoke(null, new object[] { go }) as IEnumerable;
            if (addedComponents == null) {
                return 0;
            }

            int reverted = 0;
            foreach (var addedComponent in addedComponents) {
                var instanceComponent = GetPropertyValue<Component>(addedComponent, "instanceComponent");
                if (!(instanceComponent is Collider)) {
                    continue;
                }

                try {
                    revertMethod.Invoke(null, new object[] { instanceComponent, InteractionMode.AutomatedAction });
                    reverted++;
                }
                catch (Exception ex) {
                    report.AppendLine("- WARNING: failed to remove added collider override on `" + GetPath(go.transform) + "`: " + ex.Message);
                }
            }

            return reverted;
        }

        static int RevertRemovedPrefabColliderOverrides(GameObject go, StringBuilder report) {
            var method = typeof(PrefabUtility).GetMethod("GetRemovedComponents", new[] { typeof(GameObject) });
            var revertMethod = typeof(PrefabUtility).GetMethod("RevertRemovedComponent", new[] { typeof(GameObject), typeof(Component), typeof(InteractionMode) });
            if (method == null || revertMethod == null) {
                return 0;
            }

            var removedComponents = method.Invoke(null, new object[] { go }) as IEnumerable;
            if (removedComponents == null) {
                return 0;
            }

            int reverted = 0;
            foreach (var removedComponent in removedComponents) {
                var assetComponent = GetPropertyValue<Component>(removedComponent, "assetComponent");
                if (!(assetComponent is Collider)) {
                    continue;
                }

                var containingObject = GetPropertyValue<GameObject>(removedComponent, "containingInstanceGameObject");
                if (containingObject == null) {
                    containingObject = go;
                }

                try {
                    revertMethod.Invoke(null, new object[] { containingObject, assetComponent, InteractionMode.AutomatedAction });
                    reverted++;
                }
                catch (Exception ex) {
                    report.AppendLine("- WARNING: failed to restore removed collider override on `" + GetPath(go.transform) + "`: " + ex.Message);
                }
            }

            return reverted;
        }

        static T GetPropertyValue<T>(object source, string propertyName) where T : class {
            if (source == null) {
                return null;
            }

            var property = source.GetType().GetProperty(propertyName);
            return property != null ? property.GetValue(source) as T : null;
        }

        static bool IsBngFrameworkPath(string path) {
            return !string.IsNullOrEmpty(path) && path.StartsWith(BngFrameworkPath, StringComparison.Ordinal);
        }

        static string GetPath(Transform transform) {
            if (transform == null) {
                return string.Empty;
            }

            string path = transform.name;
            var current = transform.parent;
            while (current != null) {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }

        public class ProtectionResult {
            public int Errors;
            public int ScenesChecked;
            public int BngObjectsChecked;
            public int ColliderPropertyOverridesReverted;
            public int AddedColliderOverridesRemoved;
            public int RemovedPrefabCollidersRestored;
        }
    }
}
