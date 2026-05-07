using System;
using System.IO;
using System.Text;
using OneGamePrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype.EditorTools {

    public static class OGPrototypeColliderNormalizer {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string ReportPath = DataPath + "/OG_ColliderNormalizationReport.md";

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

        [MenuItem("OneGame/Prototype/Normalize Model Colliders")]
        public static void NormalizeGreyboxCollidersMenu() {
            var result = NormalizeGreyboxColliders();
            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame collider normalization failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame collider normalization finished. See " + ReportPath);
            }
        }

        public static void NormalizeGreyboxCollidersBatch() {
            var result = NormalizeGreyboxColliders();
            if (result.ErrorCount > 0) {
                throw new Exception("OneGame collider normalization failed with " + result.ErrorCount + " errors. See " + ReportPath);
            }
        }

        public static ColliderNormalizeResult NormalizeGreyboxColliders() {
            Directory.CreateDirectory(DataPath);

            var result = new ColliderNormalizeResult();
            var report = new StringBuilder();
            report.AppendLine("# OneGame Collider Normalization Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();

            foreach (string sceneName in SceneNames) {
                NormalizeScene(sceneName, result, report);
            }

            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.ErrorCount);
            report.AppendLine("- Scenes checked: " + result.SceneCount);
            report.AppendLine("- Solid colliders checked: " + result.SolidColliderCount);
            report.AppendLine("- Box colliders fitted: " + result.BoxColliderCount);
            report.AppendLine("- Uniform sphere colliders kept: " + result.UniformSphereCount);
            report.AppendLine("- Interaction trigger boxes fitted: " + result.TriggerBoxColliderCount);
            report.AppendLine("- Interaction trigger spheres kept: " + result.TriggerSphereColliderCount);
            report.AppendLine("- Other trigger colliders skipped: " + result.OtherTriggerColliderCount);
            report.AppendLine("- BNG prefab objects skipped: " + result.BngPrefabObjectSkippedCount);
            report.AppendLine();

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();
            return result;
        }

        static void NormalizeScene(string sceneName, ColliderNormalizeResult result, StringBuilder report) {
            result.SceneCount++;
            string path = ScenesPath + "/" + sceneName + ".unity";

            report.AppendLine("## " + sceneName);
            report.AppendLine();

            if (!File.Exists(path)) {
                result.ErrorCount++;
                report.AppendLine("- ERROR: scene file missing: `" + path + "`.");
                report.AppendLine();
                return;
            }

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid()) {
                result.ErrorCount++;
                report.AppendLine("- ERROR: scene could not be opened: `" + path + "`.");
                report.AppendLine();
                return;
            }

            var root = FindGeneratedRoot(scene);
            if (root == null) {
                result.ErrorCount++;
                report.AppendLine("- ERROR: `OG_SceneRoot` with `OGGeneratedSceneRoot` missing.");
                report.AppendLine();
                return;
            }

            int sceneSolid = 0;
            int sceneBox = 0;
            int sceneSphere = 0;
            int sceneOtherTrigger = 0;
            int sceneTriggerBox = 0;
            int sceneTriggerSphere = 0;
            int sceneBngPrefabSkipped = 0;

            foreach (var transform in root.GetComponentsInChildren<Transform>(true)) {
                if (transform == null) {
                    continue;
                }

                if (OGBngPrefabColliderProtector.IsBngFrameworkPrefabInstance(transform.gameObject)) {
                    sceneBngPrefabSkipped++;
                    result.BngPrefabObjectSkippedCount++;
                    continue;
                }

                var interactionTrigger = transform.GetComponent<OGInteractionTrigger>();
                if (interactionTrigger != null) {
                    OGModelColliderUtility.NormalizeInteractionTriggerCollider(interactionTrigger.gameObject, interactionTrigger.target != null ? interactionTrigger.target.gameObject : null, 1f);
                    foreach (var triggerCollider in interactionTrigger.GetComponents<Collider>()) {
                        if (triggerCollider == null || !triggerCollider.isTrigger) {
                            continue;
                        }

                        result.TriggerColliderCount++;
                        if (triggerCollider is BoxCollider) {
                            sceneTriggerBox++;
                            result.TriggerBoxColliderCount++;
                        }
                        else if (triggerCollider is SphereCollider) {
                            sceneTriggerSphere++;
                            result.TriggerSphereColliderCount++;
                        }
                    }

                    EditorUtility.SetDirty(interactionTrigger.gameObject);
                    continue;
                }

                var colliders = transform.GetComponents<Collider>();
                bool hasSolidCollider = false;
                foreach (var collider in colliders) {
                    if (collider == null) {
                        continue;
                    }

                    if (collider.isTrigger) {
                        sceneOtherTrigger++;
                        result.OtherTriggerColliderCount++;
                    }
                    else {
                        hasSolidCollider = true;
                    }
                }

                if (!hasSolidCollider) {
                    continue;
                }

                var go = transform.gameObject;
                OGModelColliderUtility.NormalizeExistingSolidColliders(go);

                foreach (var collider in go.GetComponents<Collider>()) {
                    if (collider == null || collider.isTrigger) {
                        continue;
                    }

                    sceneSolid++;
                    result.SolidColliderCount++;

                    if (collider is BoxCollider) {
                        sceneBox++;
                        result.BoxColliderCount++;
                    }
                    else if (collider is SphereCollider && OGModelColliderUtility.IsVisibleUniformSphere(go)) {
                        sceneSphere++;
                        result.UniformSphereCount++;
                    }
                    else {
                        result.ErrorCount++;
                        report.AppendLine("- ERROR: `" + GetPath(go.transform) + "` still has unsupported solid collider `" + collider.GetType().Name + "`.");
                    }
                }

                EditorUtility.SetDirty(go);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            report.AppendLine("- Solid colliders checked: " + sceneSolid);
            report.AppendLine("- Box colliders fitted: " + sceneBox);
            report.AppendLine("- Uniform sphere colliders kept: " + sceneSphere);
            report.AppendLine("- Interaction trigger boxes fitted: " + sceneTriggerBox);
            report.AppendLine("- Interaction trigger spheres kept: " + sceneTriggerSphere);
            report.AppendLine("- Other trigger colliders skipped: " + sceneOtherTrigger);
            report.AppendLine("- BNG prefab objects skipped: " + sceneBngPrefabSkipped);
            report.AppendLine();
        }

        static OGGeneratedSceneRoot FindGeneratedRoot(Scene scene) {
            foreach (var root in scene.GetRootGameObjects()) {
                if (root == null) {
                    continue;
                }

                var generatedRoot = root.GetComponent<OGGeneratedSceneRoot>();
                if (generatedRoot != null) {
                    return generatedRoot;
                }
            }

            return null;
        }

        static string GetPath(Transform transform) {
            if (transform == null) {
                return "";
            }

            string path = transform.name;
            var parent = transform.parent;
            while (parent != null) {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }

        public class ColliderNormalizeResult {
            public int ErrorCount;
            public int SceneCount;
            public int SolidColliderCount;
            public int BoxColliderCount;
            public int UniformSphereCount;
            public int TriggerColliderCount;
            public int TriggerBoxColliderCount;
            public int TriggerSphereColliderCount;
            public int OtherTriggerColliderCount;
            public int BngPrefabObjectSkippedCount;
        }
    }
}
