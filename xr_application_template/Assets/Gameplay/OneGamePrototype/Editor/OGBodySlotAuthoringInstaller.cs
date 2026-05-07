using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OneGamePrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype.EditorTools {

    public static class OGBodySlotAuthoringInstaller {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string ReportPath = DataPath + "/OG_BodySlotAuthoringReport.md";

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

        [MenuItem("OneGame/Prototype/Install Body Slot Authoring")]
        public static void InstallBodySlotAuthoringMenu() {
            InstallBodySlotAuthoringBatch();
        }

        public static void InstallBodySlotAuthoringBatch() {
            var result = Run(true);
            if (result.Errors > 0) {
                throw new Exception("OneGame body slot authoring install failed with " + result.Errors + " errors. See " + ReportPath);
            }
        }

        [MenuItem("OneGame/Prototype/Validate Body Slot Authoring")]
        public static void ValidateBodySlotAuthoringMenu() {
            ValidateBodySlotAuthoringBatch();
        }

        public static void ValidateBodySlotAuthoringBatch() {
            var result = Run(false);
            if (result.Errors > 0) {
                throw new Exception("OneGame body slot authoring validation failed with " + result.Errors + " errors. See " + ReportPath);
            }
        }

        public static void InstallAndValidateBodySlotAuthoringBatch() {
            var result = Run(true);
            if (result.Errors > 0) {
                throw new Exception("OneGame body slot authoring validation failed with " + result.Errors + " errors. See " + ReportPath);
            }
        }

        static Result Run(bool install) {
            Directory.CreateDirectory(DataPath);
            var result = new Result();
            var report = new StringBuilder();
            report.AppendLine("# OneGame Body Slot Authoring Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine("- Mode: " + (install ? "install" : "validate"));
            report.AppendLine();

            foreach (var sceneName in SceneNames) {
                ProcessScene(sceneName, install, result, report);
            }

            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.Errors);
            report.AppendLine("- Warnings: " + result.Warnings);
            report.AppendLine("- Scenes checked: " + result.Scenes);
            report.AppendLine("- Authoring anchors checked: " + result.Anchors);
            report.AppendLine();

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();

            if (result.Errors == 0) {
                Debug.Log("OneGame body slot authoring validation passed. See " + ReportPath);
            }
            else {
                Debug.LogError("OneGame body slot authoring validation failed. See " + ReportPath);
            }

            return result;
        }

        static void ProcessScene(string sceneName, bool install, Result result, StringBuilder report) {
            result.Scenes++;
            report.AppendLine("## " + sceneName);
            report.AppendLine();

            string scenePath = ScenesPath + "/" + sceneName + ".unity";
            if (!File.Exists(scenePath)) {
                AddError(result, report, "Scene missing: `" + scenePath + "`.");
                report.AppendLine();
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var installer = UnityEngine.Object.FindObjectOfType<OGPlayerBodySlotInstaller>(true);
            if (installer == null) {
                var runtime = FindRoot(scene, "OG_Runtime");
                if (runtime == null) {
                    AddError(result, report, "Scene is missing `OG_Runtime`.");
                    report.AppendLine();
                    return;
                }

                installer = runtime.AddComponent<OGPlayerBodySlotInstaller>();
                EditorUtility.SetDirty(runtime);
            }

            if (install) {
                RebuildInvalidAuthoringRoot(installer, report);
                installer.EnsureEditorPreviewSlots();
                EditorUtility.SetDirty(installer);
                if (installer.authoringRoot != null) {
                    MarkHierarchyDirty(installer.authoringRoot);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            ValidateInstaller(sceneName, installer, result, report);
            report.AppendLine();
        }

        static void RebuildInvalidAuthoringRoot(OGPlayerBodySlotInstaller installer, StringBuilder report) {
            var root = FindAuthoringRoot(installer);
            if (root == null) {
                return;
            }

            bool needsRebuild = false;
            var preserved = new Dictionary<string, OGBodySlotLayoutSpec>();
            int namedAnchorObjects = 0;

            foreach (var transform in root.GetComponentsInChildren<Transform>(true)) {
                if (transform == null || !transform.name.StartsWith("OG_BodySlotAnchor_", StringComparison.Ordinal)) {
                    continue;
                }

                namedAnchorObjects++;
            }

            if (namedAnchorObjects != OGPlayerBodySlotRig.ExpectedSlotCount) {
                needsRebuild = true;
            }

            foreach (var spec in OGBodySlotLayoutDefaults.Slots) {
                var anchorTransform = root.Find("OG_BodySlotAnchor_" + spec.slotId);
                if (anchorTransform == null) {
                    needsRebuild = true;
                    continue;
                }

                var anchors = anchorTransform.GetComponents<OGBodySlotAnchor>();
                var behaviours = anchorTransform.GetComponents<MonoBehaviour>();
                var colliders = anchorTransform.GetComponents<SphereCollider>();
                if (anchors.Length != 1 || behaviours.Length != 1 || colliders.Length != 1 || anchorTransform.Find("PreviewSphere") == null) {
                    needsRebuild = true;
                }

                if (anchors.Length == 1 && OGBodySlotLayoutDefaults.IsKnownSlotId(anchors[0].slotId)) {
                    preserved[anchors[0].slotId] = anchors[0].ToLayoutSpec();
                }
            }

            if (!needsRebuild) {
                return;
            }

            var parent = root.parent != null ? root.parent : installer.transform;
            var localPosition = root.localPosition;
            var localRotation = root.localRotation;
            var localScale = root.localScale;

            UnityEngine.Object.DestroyImmediate(root.gameObject);
            installer.authoringRoot = null;
            installer.EnsureEditorPreviewSlots();

            var rebuilt = FindAuthoringRoot(installer);
            if (rebuilt != null) {
                rebuilt.SetParent(parent, false);
                rebuilt.localPosition = localPosition;
                rebuilt.localRotation = localRotation;
                rebuilt.localScale = localScale;

                foreach (var anchor in rebuilt.GetComponentsInChildren<OGBodySlotAnchor>(true)) {
                    if (anchor != null && preserved.TryGetValue(anchor.slotId, out var editedSpec)) {
                        anchor.ApplyLayoutSpec(editedSpec, false);
                    }
                }
            }

            report.AppendLine("- INFO: Rebuilt stale `OG_BodySlotAuthoring` root and removed duplicate body slot script residue.");
        }

        static Transform FindAuthoringRoot(OGPlayerBodySlotInstaller installer) {
            if (installer == null) {
                return null;
            }

            if (installer.authoringRoot != null) {
                return installer.authoringRoot;
            }

            var direct = installer.transform.Find("OG_BodySlotAuthoring");
            if (direct != null) {
                return direct;
            }

            Transform best = null;
            int bestCount = -1;
            foreach (var candidate in installer.GetComponentsInChildren<Transform>(true)) {
                if (candidate == null || candidate.name != "OG_BodySlotAuthoring") {
                    continue;
                }

                int count = 0;
                foreach (var child in candidate.GetComponentsInChildren<Transform>(true)) {
                    if (child != null && child.name.StartsWith("OG_BodySlotAnchor_", StringComparison.Ordinal)) {
                        count++;
                    }
                }

                if (count > bestCount) {
                    best = candidate;
                    bestCount = count;
                }
            }

            return best;
        }

        static void ValidateInstaller(string sceneName, OGPlayerBodySlotInstaller installer, Result result, StringBuilder report) {
            if (installer == null) {
                AddError(result, report, "Scene is missing `OGPlayerBodySlotInstaller`.");
                return;
            }

            var anchors = installer.GetAuthoringSlots();
            if (anchors.Length != OGPlayerBodySlotRig.ExpectedSlotCount) {
                AddError(result, report, "Expected " + OGPlayerBodySlotRig.ExpectedSlotCount + " authoring anchors, found " + anchors.Length + ".");
            }

            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var anchor in anchors) {
                if (anchor == null) {
                    continue;
                }

                result.Anchors++;
                if (!OGBodySlotLayoutDefaults.IsKnownSlotId(anchor.slotId)) {
                    AddError(result, report, "Unknown body slot id on `" + anchor.name + "`: `" + anchor.slotId + "`.");
                    continue;
                }

                if (!seen.Add(anchor.slotId)) {
                    AddError(result, report, "Duplicate body slot id `" + anchor.slotId + "`.");
                }

                if (anchor.radius > 0.13f) {
                    AddError(result, report, "Body slot `" + anchor.slotId + "` preview radius is too large: " + anchor.radius.ToString("0.00") + ".");
                }

                var collider = anchor.GetComponent<SphereCollider>();
                if (collider == null || !collider.isTrigger) {
                    AddError(result, report, "Body slot `" + anchor.slotId + "` should have a trigger `SphereCollider` for editor selection.");
                }

                if (anchor.transform.Find("PreviewSphere") == null) {
                    AddError(result, report, "Body slot `" + anchor.slotId + "` is missing editor preview sphere.");
                }
            }

            foreach (var spec in OGBodySlotLayoutDefaults.Slots) {
                if (!seen.Contains(spec.slotId)) {
                    AddError(result, report, "Missing body slot authoring anchor `" + spec.slotId + "`.");
                }
            }

            if (installer.authoringRoot == null) {
                AddError(result, report, "`" + sceneName + "` missing `OG_BodySlotAuthoring` root.");
            }
            else {
                report.AppendLine("- OK: `OG_BodySlotAuthoring` has " + anchors.Length + " editable anchors.");
            }
        }

        static GameObject FindRoot(Scene scene, string name) {
            foreach (var root in scene.GetRootGameObjects()) {
                if (root != null && root.name == name) {
                    return root;
                }
            }

            return null;
        }

        static void MarkHierarchyDirty(Transform root) {
            if (root == null) {
                return;
            }

            foreach (var transform in root.GetComponentsInChildren<Transform>(true)) {
                if (transform == null) {
                    continue;
                }

                EditorUtility.SetDirty(transform.gameObject);
                foreach (var component in transform.GetComponents<Component>()) {
                    if (component != null) {
                        EditorUtility.SetDirty(component);
                    }
                }
            }
        }

        static void AddError(Result result, StringBuilder report, string message) {
            result.Errors++;
            report.AppendLine("- ERROR: " + message);
        }

        class Result {
            public int Errors;
            public int Warnings;
            public int Scenes;
            public int Anchors;
        }
    }
}
