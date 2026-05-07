using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BNG;
using OneGamePrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public static class OGPrototypeRuntimeSmokeValidator {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string ReportPath = DataPath + "/OG_RuntimeSmokeReport.md";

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

        [MenuItem("OneGame/Prototype/Validate Runtime Smoke")]
        public static void ValidateRuntimeSmokeMenu() {
            var result = RunValidation();
            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame runtime smoke validation failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame runtime smoke validation passed. See " + ReportPath);
            }
        }

        public static void ValidateRuntimeSmokeBatch() {
            var result = RunValidation();
            if (result.ErrorCount > 0) {
                throw new Exception("OneGame runtime smoke validation failed with " + result.ErrorCount + " errors. See " + ReportPath);
            }
        }

        static SmokeResult RunValidation() {
            Directory.CreateDirectory(DataPath);

            var result = new SmokeResult();
            var report = new StringBuilder();
            report.AppendLine("# OneGame Runtime Smoke Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();

            foreach (var sceneName in SceneNames) {
                ValidateScene(sceneName, result, report);
            }

            SmokeInteractionTriggerColliderFactory(result, report);

            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.ErrorCount);
            report.AppendLine("- Warnings: " + result.WarningCount);
            report.AppendLine("- Scenes checked: " + result.SceneCount);
            report.AppendLine("- Interaction trigger factory checks: " + result.InteractionTriggerFactoryCheckCount);
            report.AppendLine("- Resource nodes initialized: " + result.ResourceNodeCount);
            report.AppendLine("- VREmulator checks: " + result.VrEmulatorCheckCount);
            report.AppendLine("- Movement tuning checks: " + result.MovementCheckCount);
            report.AppendLine("- HUD checks: " + result.HudCheckCount);
            report.AppendLine("- Body slot checks: " + result.BodySlotCheckCount);
            report.AppendLine("- Body slot authoring checks: " + result.BodySlotAuthoringCheckCount);
            report.AppendLine("- Resource tool checks: " + result.ResourceToolCheckCount);
            report.AppendLine("- Portal checks: " + result.PortalCheckCount);
            report.AppendLine("- Weapon checks: " + result.WeaponCheckCount);
            report.AppendLine();

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();

            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame runtime smoke validation failed. Errors: " + result.ErrorCount + ", warnings: " + result.WarningCount);
            }
            else {
                Debug.Log("OneGame runtime smoke validation passed. Warnings: " + result.WarningCount);
            }

            return result;
        }

        static void ValidateScene(string sceneName, SmokeResult result, StringBuilder report) {
            result.SceneCount++;
            report.AppendLine("## " + sceneName);
            report.AppendLine();

            string path = ScenesPath + "/" + sceneName + ".unity";
            if (!File.Exists(path)) {
                AddError(result, report, "Scene file missing: `" + path + "`.");
                return;
            }

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            var capturedLogs = new List<string>();
            Application.LogCallback handler = (condition, stackTrace, type) => {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) {
                    capturedLogs.Add(type + ": " + condition + "\n" + stackTrace);
                }
            };

            Application.logMessageReceived += handler;
            try {
                SmokeResourceNodes(result, report);
                SmokeVREmulator(result, report);
                SmokeMovementTuning(result, report);
                SmokeBodySlots(result, report);
                SmokeHUD(result, report);
                SmokePortalMode(result, report);
                SmokeGrabAndCombat(result, report);
                SmokeTutorialResourceTools(sceneName, result, report);
                SmokeTutorialSafety(sceneName, result, report);
            }
            finally {
                Application.logMessageReceived -= handler;
            }

            foreach (var log in capturedLogs) {
                if (log.Contains("doesn't have a color property") ||
                    log.Contains("NullReferenceException") ||
                    log.Contains("Object reference not set")) {
                    AddError(result, report, "Runtime smoke log error:\n\n```text\n" + log.Trim() + "\n```");
                }
            }

            if (capturedLogs.Count == 0) {
                report.AppendLine("- OK: no runtime smoke errors captured.");
            }
            else {
                report.AppendLine("- Captured error logs: " + capturedLogs.Count);
            }

            report.AppendLine();
        }

        static void SmokeResourceNodes(SmokeResult result, StringBuilder report) {
            var nodes = UnityEngine.Object.FindObjectsOfType<OGResourceNode>(true);
            var startMethod = typeof(OGResourceNode).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
            if (startMethod == null) {
                AddError(result, report, "`OGResourceNode.Start` method not found.");
                return;
            }

            foreach (var node in nodes) {
                try {
                    startMethod.Invoke(node, null);
                    result.ResourceNodeCount++;
                }
                catch (TargetInvocationException ex) {
                    AddError(result, report, "Resource node start failed on `" + node.name + "`: " + ex.InnerException);
                }
                catch (Exception ex) {
                    AddError(result, report, "Resource node start failed on `" + node.name + "`: " + ex);
                }
            }

            report.AppendLine("- Resource nodes initialized: " + nodes.Length);
        }

        static void SmokeVREmulator(SmokeResult result, StringBuilder report) {
            var emulators = UnityEngine.Object.FindObjectsOfType<VREmulator>(true);
            if (emulators.Length == 0) {
                report.AppendLine("- VREmulator: not present.");
                return;
            }

            foreach (var resolver in UnityEngine.Object.FindObjectsOfType<OGSceneSpawnResolver>(true)) {
                InvokeIfExists(resolver, "Awake");
            }

            ValidateAnchor(result, report, "CameraRig", false);
            ValidateAnchor(result, report, "LeftHandAnchor", true);
            ValidateAnchor(result, report, "RightHandAnchor", true);
            ValidateAnchor(result, report, "LeftControllerAnchor", true);
            ValidateAnchor(result, report, "RightControllerAnchor", true);

            foreach (var emulator in emulators) {
                try {
                    InvokeIfExists(emulator, "Start");
                    InvokeIfExists(emulator, "OnDisable");
                    result.VrEmulatorCheckCount++;
                }
                catch (TargetInvocationException ex) {
                    AddError(result, report, "VREmulator smoke failed on `" + emulator.name + "`: " + ex.InnerException);
                }
                catch (Exception ex) {
                    AddError(result, report, "VREmulator smoke failed on `" + emulator.name + "`: " + ex);
                }
            }

            report.AppendLine("- VREmulator checked: " + emulators.Length);
        }

        static void SmokeMovementTuning(SmokeResult result, StringBuilder report) {
            var tuner = UnityEngine.Object.FindObjectOfType<OGPlayerMovementTuner>(true);
            if (tuner == null) {
                AddError(result, report, "Scene is missing `OGPlayerMovementTuner`.");
                return;
            }

            tuner.ApplyToScene();

            var locomotions = UnityEngine.Object.FindObjectsOfType<SmoothLocomotion>(true);
            if (locomotions.Length == 0) {
                AddWarning(result, report, "No `SmoothLocomotion` found for movement tuning.");
                return;
            }

            foreach (var locomotion in locomotions) {
                result.MovementCheckCount++;
                if (locomotion.MovementSpeed < 2f) {
                    AddError(result, report, "`" + locomotion.name + "` MovementSpeed is too slow: " + locomotion.MovementSpeed.ToString("0.00"));
                }

                if (locomotion.SprintSpeed < 2.8f) {
                    AddError(result, report, "`" + locomotion.name + "` SprintSpeed is too slow: " + locomotion.SprintSpeed.ToString("0.00"));
                }

                if (locomotion.StrafeSpeed < 1.5f) {
                    AddError(result, report, "`" + locomotion.name + "` StrafeSpeed is too slow: " + locomotion.StrafeSpeed.ToString("0.00"));
                }
            }

            report.AppendLine("- Movement tuning checked: " + locomotions.Length);
        }

        static void SmokeHUD(SmokeResult result, StringBuilder report) {
            var hud = UnityEngine.Object.FindObjectOfType<OGPrototypeHUD>(true);
            if (hud == null) {
                AddError(result, report, "Scene is missing `OGPrototypeHUD`.");
                return;
            }

            hud.ShowMessage("运行时烟测");
            hud.ShowDialogue("系统", "对话面板烟测。");
            result.HudCheckCount++;
            report.AppendLine("- HUD checked: 1");
        }

        static void SmokeBodySlots(SmokeResult result, StringBuilder report) {
            var installers = UnityEngine.Object.FindObjectsOfType<OGPlayerBodySlotInstaller>(true);
            if (installers.Length != 1) {
                AddError(result, report, "Scene should have exactly one `OGPlayerBodySlotInstaller`, found " + installers.Length + ".");
                return;
            }

            var player = UnityEngine.Object.FindObjectOfType<BNGPlayerController>(true);
            if (player == null) {
                AddError(result, report, "Scene is missing `BNGPlayerController` for body slots.");
                return;
            }

            installers[0].EnsureEditorPreviewSlots();
            var authoredSlots = installers[0].GetAuthoringSlots();
            result.BodySlotAuthoringCheckCount += authoredSlots.Length;
            if (authoredSlots.Length != OGPlayerBodySlotRig.ExpectedSlotCount) {
                AddError(result, report, "Body slot editor authoring should expose " + OGPlayerBodySlotRig.ExpectedSlotCount + " editable anchors, found " + authoredSlots.Length + ".");
            }

            foreach (var authored in authoredSlots) {
                if (authored == null) {
                    continue;
                }

                if (authored.transform.Find("PreviewSphere") == null) {
                    AddError(result, report, "Body slot editor authoring `" + authored.slotId + "` has no visible preview sphere.");
                }
            }

            installers[0].Install();
            var rig = UnityEngine.Object.FindObjectOfType<OGPlayerBodySlotRig>(true);
            if (rig == null) {
                AddError(result, report, "Body slot rig was not created.");
                return;
            }

            result.BodySlotCheckCount++;
            if (rig.BodySlotCount != OGPlayerBodySlotRig.ExpectedSlotCount) {
                AddError(result, report, "Body slot rig should create " + OGPlayerBodySlotRig.ExpectedSlotCount + " slots, found " + rig.BodySlotCount + ".");
            }

            var points = new List<OGBodySlotPoint>(rig.GetComponentsInChildren<OGBodySlotPoint>(true));
            var ids = new HashSet<string>();
            foreach (var point in points) {
                if (point == null) {
                    continue;
                }

                ids.Add(point.slotId);
                var sphere = point.GetComponent<SphereCollider>();
                if (sphere == null || !sphere.isTrigger || !sphere.enabled) {
                    AddError(result, report, "Body slot `" + point.slotId + "` is missing an enabled trigger sphere.");
                }
                else if (sphere.radius > 0.13f) {
                    AddError(result, report, "Body slot `" + point.slotId + "` trigger is too large: " + sphere.radius.ToString("0.00") + ".");
                }

                if (point.slotId.StartsWith("Waist", StringComparison.Ordinal)) {
                    if (point.heightRatio > 0.52f || point.maxHeight > 0.9f) {
                        AddError(result, report, "Waist body slot `" + point.slotId + "` is too high.");
                    }
                }
                else if (point.slotId.StartsWith("Chest", StringComparison.Ordinal)) {
                    if (point.heightRatio > 0.66f || point.maxHeight > 1.15f) {
                        AddError(result, report, "Chest body slot `" + point.slotId + "` is too high.");
                    }
                }
                else if (point.slotId.StartsWith("Scapula", StringComparison.Ordinal)) {
                    if (point.heightRatio > 0.7f || point.maxHeight > 1.22f) {
                        AddError(result, report, "Scapula body slot `" + point.slotId + "` is too high.");
                    }
                }

                var snapZone = point.GetComponent<SnapZone>();
                if (snapZone == null) {
                    AddError(result, report, "Body slot `" + point.slotId + "` is missing `SnapZone`.");
                }
                else {
                    if (snapZone.AutoSnapItem) {
                        AddError(result, report, "Body slot `" + point.slotId + "` should not auto-snap nearby held items.");
                    }

                    if (snapZone.MaxDropTime > 0.001f) {
                        AddError(result, report, "Body slot `" + point.slotId + "` should require confirm input instead of drop-time snapping.");
                    }
                }

                if (point.GetComponent<GrabbablesInTrigger>() == null) {
                    AddError(result, report, "Body slot `" + point.slotId + "` is missing `GrabbablesInTrigger`.");
                }

                if (point.GetComponent<GrabAction>() == null) {
                    AddError(result, report, "Body slot `" + point.slotId + "` is missing `GrabAction`.");
                }

                if (point.unsnapDropGraceSeconds <= 0f) {
                    AddError(result, report, "Body slot `" + point.slotId + "` has no unsnap drop grace.");
                }

                if (point.visual == null || point.visual.GetComponent<LineRenderer>() == null || !point.visual.IsVisible()) {
                    AddError(result, report, "Body slot `" + point.slotId + "` has no visible OneGame slot ring.");
                }
            }

            string[] expectedIds = {
                "WaistFront_L",
                "WaistFront_R",
                "WaistSide_L",
                "WaistSide_R",
                "Chest_L",
                "Chest_R",
                "Scapula_L",
                "Scapula_R"
            };

            foreach (var expectedId in expectedIds) {
                if (!ids.Contains(expectedId)) {
                    AddError(result, report, "Missing body slot `" + expectedId + "`.");
                }
            }

            if (rig.DefaultBodySlotCount <= 0) {
                AddWarning(result, report, "No default BNG body SnapZones were found to disable.");
            }

            if (rig.ActiveDefaultBodySlotCount > 0) {
                AddError(result, report, "Default BNG body SnapZones are still active: " + rig.ActiveDefaultBodySlotCount + ".");
            }

            if (rig.ActiveDefaultBodySlotVisualCount > 0) {
                AddError(result, report, "Default BNG body slot visuals are still active: " + rig.ActiveDefaultBodySlotVisualCount + ".");
            }

            report.AppendLine("- Body slots checked: " + points.Count + " OneGame slots, editable anchors: " + authoredSlots.Length + ", default active after disable: " + rig.ActiveDefaultBodySlotCount + ", default visuals active: " + rig.ActiveDefaultBodySlotVisualCount);

            if (!Application.isPlaying && rig != null) {
                UnityEngine.Object.DestroyImmediate(rig.gameObject);
            }
        }

        static void SmokePortalMode(SmokeResult result, StringBuilder report) {
            var portals = UnityEngine.Object.FindObjectsOfType<OGScenePortal>(true);
            foreach (var portal in portals) {
                result.PortalCheckCount++;
                if (portal.autoTeleportOnEnter) {
                    AddError(result, report, "Portal `" + portal.name + "` teleports without click confirmation.");
                }

                if (portal.confirmDistance < 1f) {
                    AddWarning(result, report, "Portal `" + portal.name + "` confirmDistance is short.");
                }

                if (portal.teleportCooldownSeconds < 0.5f) {
                    AddWarning(result, report, "Portal `" + portal.name + "` teleport cooldown is short.");
                }
            }

            report.AppendLine("- Portals checked: " + portals.Length);
        }

        static void SmokeGrabAndCombat(SmokeResult result, StringBuilder report) {
            var weapons = UnityEngine.Object.FindObjectsOfType<OGWeapon>(true);
            foreach (var weapon in weapons) {
                result.WeaponCheckCount++;
                var grab = weapon.GetComponent<Grabbable>();
                if (grab == null) {
                    AddError(result, report, "Weapon `" + weapon.name + "` is missing `Grabbable`.");
                    continue;
                }

                if (!grab.MakeChildCollidersGrabbable && weapon.GetComponentsInChildren<GrabbableChild>(true).Length == 0) {
                    AddError(result, report, "Weapon `" + weapon.name + "` has no grabbable child colliders.");
                }

                if (weapon.GetComponentsInChildren<OGWeaponHitbox>(true).Length == 0) {
                    AddError(result, report, "Weapon `" + weapon.name + "` has no `OGWeaponHitbox`.");
                }
            }

            report.AppendLine("- Weapons checked: " + weapons.Length);
        }

        static void SmokeTutorialResourceTools(string sceneName, SmokeResult result, StringBuilder report) {
            if (sceneName != "OG_00_TutorialTraining") {
                return;
            }

            CheckResourceTool("axe", "wood", result, report);
            CheckResourceTool("pickaxe", "stone", result, report);
        }

        static void CheckResourceTool(string weaponId, string resourceId, SmokeResult result, StringBuilder report) {
            var weapon = FindSceneWeapon(weaponId);
            if (weapon == null) {
                AddError(result, report, "Tutorial scene is missing harvest tool `" + weaponId + "`.");
                return;
            }

            var resource = FindSceneResource(resourceId);
            if (resource == null) {
                AddError(result, report, "Tutorial scene is missing harvest resource `" + resourceId + "`.");
                return;
            }

            result.ResourceToolCheckCount++;
            if (!resource.TryToolHit(weapon, 1f)) {
                AddError(result, report, "Harvest tool `" + weaponId + "` cannot hit resource `" + resourceId + "`.");
            }
            else {
                report.AppendLine("- Resource tool checked: `" + weaponId + "` -> `" + resourceId + "`.");
            }
        }

        static OGWeapon FindSceneWeapon(string weaponId) {
            string preferredName = "OG_Tutorial_Tool_" + weaponId;
            OGWeapon fallback = null;
            foreach (var weapon in UnityEngine.Object.FindObjectsOfType<OGWeapon>(true)) {
                if (weapon == null || weapon.weaponId != weaponId) {
                    continue;
                }

                if (weapon.name == preferredName) {
                    return weapon;
                }

                if (fallback == null) {
                    fallback = weapon;
                }
            }

            return fallback;
        }

        static OGResourceNode FindSceneResource(string resourceId) {
            foreach (var resource in UnityEngine.Object.FindObjectsOfType<OGResourceNode>(true)) {
                if (resource != null && resource.resourceId == resourceId) {
                    return resource;
                }
            }

            return null;
        }

        static void SmokeTutorialSafety(string sceneName, SmokeResult result, StringBuilder report) {
            if (sceneName != "OG_00_TutorialTraining") {
                return;
            }

            var state = UnityEngine.Object.FindObjectOfType<OGGameState>(true);
            if (state == null) {
                AddError(result, report, "Tutorial scene is missing `OGGameState`.");
            }
            else if (state.tutorialMinimumHealth < 30f) {
                AddError(result, report, "`OGGameState.tutorialMinimumHealth` is too low: " + state.tutorialMinimumHealth);
            }

            int checkedEnemies = 0;
            foreach (var enemy in UnityEngine.Object.FindObjectsOfType<OGEnemyAI>(true)) {
                checkedEnemies++;
                if (!enemy.tutorialTrainingMode) {
                    AddError(result, report, "Tutorial enemy `" + enemy.name + "` is not in tutorial training mode.");
                }

                if (enemy.attackDamage > 1f || enemy.tutorialAttackDamage > 1f) {
                    AddError(result, report, "Tutorial enemy `" + enemy.name + "` damage is too high.");
                }

                if (enemy.attackCooldown < 4f) {
                    AddError(result, report, "Tutorial enemy `" + enemy.name + "` attack cooldown is too short.");
                }
            }

            report.AppendLine("- Tutorial safety enemies checked: " + checkedEnemies);
        }

        static void SmokeInteractionTriggerColliderFactory(SmokeResult result, StringBuilder report) {
            report.AppendLine("## Interaction Trigger Collider Factory");
            report.AppendLine();

            var cubeTarget = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeTarget.name = "OG_Smoke_CubeTarget";
            cubeTarget.transform.localScale = new Vector3(0.45f, 0.22f, 0.25f);
            var cubeTrigger = new GameObject("OG_InteractionTrigger");
            cubeTrigger.transform.SetParent(cubeTarget.transform, false);

            var sphereTarget = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereTarget.name = "OG_Smoke_SphereTarget";
            sphereTarget.transform.position = Vector3.right * 2f;
            sphereTarget.transform.localScale = Vector3.one * 0.34f;
            var sphereTrigger = new GameObject("OG_InteractionTrigger");
            sphereTrigger.transform.SetParent(sphereTarget.transform, false);

            var compositeTarget = new GameObject("OG_Smoke_CompositeTarget");
            var compositePartA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            compositePartA.name = "PartA";
            compositePartA.transform.SetParent(compositeTarget.transform, false);
            compositePartA.transform.localPosition = new Vector3(-0.55f, 0f, 0f);
            compositePartA.transform.localScale = new Vector3(0.28f, 0.35f, 0.28f);
            var compositePartB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            compositePartB.name = "PartB";
            compositePartB.transform.SetParent(compositeTarget.transform, false);
            compositePartB.transform.localPosition = new Vector3(0.55f, 0f, 0f);
            compositePartB.transform.localScale = new Vector3(0.28f, 0.35f, 0.28f);
            var compositeTrigger = new GameObject("OG_InteractionTrigger");
            compositeTrigger.transform.SetParent(compositeTarget.transform, false);

            try {
                OGModelColliderUtility.NormalizeInteractionTriggerCollider(cubeTrigger, cubeTarget, 0.9f);
                OGModelColliderUtility.NormalizeInteractionTriggerCollider(sphereTrigger, sphereTarget, 0.9f);
                OGModelColliderUtility.NormalizeInteractionTriggerCollider(compositeTrigger, compositeTarget, 0.9f);
                result.InteractionTriggerFactoryCheckCount += 3;

                var cubeCollider = cubeTrigger.GetComponent<Collider>();
                if (!(cubeCollider is BoxCollider) || !cubeCollider.isTrigger) {
                    AddError(result, report, "Cube interaction trigger should use an enabled `BoxCollider` trigger.");
                }

                var sphereCollider = sphereTrigger.GetComponent<Collider>();
                if (!(sphereCollider is SphereCollider) || !sphereCollider.isTrigger) {
                    AddError(result, report, "Sphere interaction trigger should use an enabled `SphereCollider` trigger.");
                }

                var compositeColliders = compositeTrigger.GetComponents<BoxCollider>();
                if (compositeColliders.Length < 2 || compositeColliders.Length > 4) {
                    AddError(result, report, "Separated multi-part interaction trigger should use a small composite set of `BoxCollider` triggers, found " + compositeColliders.Length + ".");
                }
            }
            finally {
                UnityEngine.Object.DestroyImmediate(cubeTarget);
                UnityEngine.Object.DestroyImmediate(sphereTarget);
                UnityEngine.Object.DestroyImmediate(compositeTarget);
            }

            report.AppendLine("- Cube trigger: BoxCollider required.");
            report.AppendLine("- Sphere trigger: SphereCollider allowed.");
            report.AppendLine("- Separated multi-part trigger: 2-4 BoxColliders required.");
            report.AppendLine();
        }

        static void ValidateAnchor(SmokeResult result, StringBuilder report, string anchorName, bool required) {
            if (GameObject.Find(anchorName) != null) {
                return;
            }

            if (required) {
                AddError(result, report, "Missing BNG emulator anchor `" + anchorName + "`.");
            }
            else {
                AddWarning(result, report, "Optional BNG emulator camera anchor `" + anchorName + "` not found.");
            }
        }

        static void InvokeIfExists(object target, string methodName) {
            if (target == null) {
                return;
            }

            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null) {
                method.Invoke(target, null);
            }
        }

        static void AddError(SmokeResult result, StringBuilder report, string message) {
            result.ErrorCount++;
            report.AppendLine("- ERROR: " + message);
        }

        static void AddWarning(SmokeResult result, StringBuilder report, string message) {
            result.WarningCount++;
            report.AppendLine("- WARNING: " + message);
        }

        class SmokeResult {
            public int ErrorCount;
            public int WarningCount;
            public int SceneCount;
            public int InteractionTriggerFactoryCheckCount;
            public int ResourceNodeCount;
            public int VrEmulatorCheckCount;
            public int MovementCheckCount;
            public int HudCheckCount;
            public int BodySlotCheckCount;
            public int BodySlotAuthoringCheckCount;
            public int ResourceToolCheckCount;
            public int PortalCheckCount;
            public int WeaponCheckCount;
        }
    }
}
