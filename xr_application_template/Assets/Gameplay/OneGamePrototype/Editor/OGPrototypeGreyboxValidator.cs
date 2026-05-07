using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BNG;
using OneGamePrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype.EditorTools {

    public static class OGPrototypeGreyboxValidator {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string ReportPath = DataPath + "/OG_GreyboxValidationReport.md";
        const float MinimumPlayerSpawnY = 0.95f;
        const float MinimumMovementSpeed = 2f;
        const float MinimumSprintSpeed = 2.8f;
        const float MinimumStrafeSpeed = 1.5f;
        const float MaximumWorldLabelScaleRatio = 1.1f;
        const float MinimumWorldLabelBoxWidth = 6f;
        const float MinimumWorldLabelBoxHeight = 1.5f;
        const float MinimumPlayerStartPortalDistance = 5f;
        const float MinimumPlayerStartOtherSpawnDistance = 2f;
        const float ColliderFitTolerance = 0.06f;
        const float MinimumBoxColliderThickness = 0.04f;

        static readonly SceneCheckSpec[] SceneSpecs = {
            new SceneCheckSpec("Tutorial", "OG_00_TutorialTraining", 1, 1, 4, 8, 6, 0, 1, 1, 0, 0, 0, 0, false),
            new SceneCheckSpec("Home", "OG_01_HomeMeadow", 2, 0, 0, 15, 0, 4, 1, 1, 1, 6, 3, 0, false),
            new SceneCheckSpec("Village", "OG_02_NewbieVillage", 3, 5, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false),
            new SceneCheckSpec("Forest", "OG_03_DawnwindForest", 4, 1, 11, 42, 10, 1, 0, 0, 0, 0, 0, 3, false),
            new SceneCheckSpec("Mine", "OG_04_BlackstoneMine", 2, 1, 8, 32, 0, 0, 0, 0, 0, 0, 0, 1, false),
            new SceneCheckSpec("SpiderCave", "OG_Dungeon_SpiderCave", 1, 0, 9, 0, 0, 0, 0, 0, 1, 0, 0, 0, true),
            new SceneCheckSpec("WolfDen", "OG_Dungeon_WolfDen", 1, 0, 9, 0, 0, 0, 0, 0, 1, 0, 0, 0, true),
            new SceneCheckSpec("GuardianOutpost", "OG_Dungeon_GuardianOutpost", 1, 0, 14, 0, 0, 0, 0, 1, 1, 0, 0, 0, true),
            new SceneCheckSpec("BlackstoneDeep", "OG_Dungeon_BlackstoneDeep", 1, 0, 20, 6, 1, 0, 0, 0, 1, 0, 0, 0, true)
        };

        [MenuItem("OneGame/Prototype/Validate 1.0 Greybox")]
        public static void ValidateGreyboxMenu() {
            var result = RunValidation();
            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame greybox validation failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame greybox validation passed. See " + ReportPath);
            }
        }

        public static void ValidateGreyboxBatch() {
            var result = RunValidation();
            if (result.ErrorCount > 0) {
                throw new Exception("OneGame greybox validation failed with " + result.ErrorCount + " errors. See " + ReportPath);
            }
        }

        static ValidationRunResult RunValidation() {
            Directory.CreateDirectory(DataPath);

            var result = new ValidationRunResult();
            var report = new StringBuilder();
            var knownScenes = BuildKnownSceneSet();

            report.AppendLine("# OneGame 1.0 Greybox Validation Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();

            ValidateBuildSettings(result, report, knownScenes);

            foreach (var spec in SceneSpecs) {
                ValidateScene(spec, result, report, knownScenes);
            }

            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.ErrorCount);
            report.AppendLine("- Warnings: " + result.WarningCount);
            report.AppendLine("- Scenes checked: " + result.SceneCount);
            report.AppendLine();

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();

            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame greybox validation failed. Errors: " + result.ErrorCount + ", warnings: " + result.WarningCount);
            }
            else {
                Debug.Log("OneGame greybox validation passed. Warnings: " + result.WarningCount);
            }

            return result;
        }

        static HashSet<string> BuildKnownSceneSet() {
            var set = new HashSet<string>();
            foreach (var spec in SceneSpecs) {
                set.Add(spec.SceneName);
            }
            return set;
        }

        static void ValidateBuildSettings(ValidationRunResult result, StringBuilder report, HashSet<string> knownScenes) {
            report.AppendLine("## Build Settings");
            report.AppendLine();

            var buildScenes = new HashSet<string>();
            foreach (var scene in EditorBuildSettings.scenes) {
                if (scene == null || string.IsNullOrEmpty(scene.path)) {
                    continue;
                }

                buildScenes.Add(Path.GetFileNameWithoutExtension(scene.path));
            }

            foreach (var sceneName in knownScenes) {
                if (!buildScenes.Contains(sceneName)) {
                    AddError(result, report, "Build Settings missing scene `" + sceneName + "`.");
                }
            }

            if (result.ErrorCount == 0) {
                report.AppendLine("- OK: all generated scenes are present in Build Settings.");
            }

            report.AppendLine();
        }

        static void ValidateScene(SceneCheckSpec spec, ValidationRunResult result, StringBuilder report, HashSet<string> knownScenes) {
            result.SceneCount++;
            string path = ScenesPath + "/" + spec.SceneName + ".unity";

            report.AppendLine("## " + spec.SceneName);
            report.AppendLine();

            if (!File.Exists(path)) {
                AddError(result, report, "Scene file missing: `" + path + "`.");
                report.AppendLine();
                return;
            }

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid()) {
                AddError(result, report, "Scene could not be opened: `" + path + "`.");
                report.AppendLine();
                return;
            }

            var roots = scene.GetRootGameObjects();
            var allObjects = CollectObjects(scene);
            var generatedRoot = FindFirst<OGGeneratedSceneRoot>(scene);
            var runtime = FindRootByName(roots, "OG_Runtime");

            int missingScriptCount = CountMissingScripts(allObjects);
            int missingReferenceCount = CountMissingReferences(allObjects, result, report, spec.SceneName);
            int legacyTextMeshCount = GetComponents<TextMesh>(scene).Count;
            var tmpTextCount = GetComponents<TMP_Text>(scene).Count;
            var worldLabels = GetComponents<TextMeshPro>(scene);

            CheckRequiredObject(result, report, generatedRoot != null, "`OG_SceneRoot` with `OGGeneratedSceneRoot`");
            CheckRequiredObject(result, report, runtime != null, "`OG_Runtime` root object");
            CheckRequiredObject(result, report, FindFirst<OGGameState>(scene) != null, "`OGGameState`");
            CheckRequiredObject(result, report, FindFirst<OGPlayerVitals>(scene) != null, "`OGPlayerVitals`");
            CheckRequiredObject(result, report, FindFirst<OGSceneSpawnResolver>(scene) != null, "`OGSceneSpawnResolver`");
            CheckRequiredObject(result, report, FindFirst<OGPlayerMovementTuner>(scene) != null, "`OGPlayerMovementTuner`");
            CheckRequiredObject(result, report, FindFirst<OGPrototypeHUD>(scene) != null, "`OGPrototypeHUD`");
            CheckRequiredObject(result, report, FindFirst<OGPlayerBodySlotInstaller>(scene) != null, "`OGPlayerBodySlotInstaller`");

            var spawnPoints = GetComponents<OGSpawnPoint>(scene);
            int safetyFloorCount = CountSafetyFloorColliders(allObjects);
            var playerController = FindFirst<BNGPlayerController>(scene);
            int playerStartCount = 0;
            foreach (var spawn in spawnPoints) {
                if (spawn != null && spawn.spawnId == "PlayerStart") {
                    playerStartCount++;
                }
            }

            CheckRequiredObject(result, report, playerStartCount > 0, "`OGSpawnPoint` with spawnId `PlayerStart`");
            CheckRequiredObject(result, report, playerController != null, "`BNGPlayerController`");
            CheckMinimum(result, report, "Safety Floor Collider", safetyFloorCount, 1);
            ValidateSpawnHeights(result, report, spec.SceneName, spawnPoints);
            ValidatePlayerStartPlacement(result, report, spec.SceneName, spawnPoints, GetComponents<OGScenePortal>(scene));
            ValidatePlayerFallSafety(result, report, spec.SceneName, playerController);
            ValidateMovementTuning(result, report, spec.SceneName, playerController, FindFirst<OGPlayerMovementTuner>(scene));

            int portalCount = GetComponents<OGScenePortal>(scene).Count;
            int npcCount = GetComponents<OGNpcActor>(scene).Count;
            int enemyCount = GetComponents<OGEnemyAI>(scene).Count;
            int resourceCount = GetComponents<OGResourceNode>(scene).Count;
            int pickupCount = GetComponents<OGPickupItem>(scene).Count;
            int petTameableCount = GetComponents<OGPetTameable>(scene).Count;
            int petCompanionCount = GetComponents<OGPetCompanion>(scene).Count;
            int petCount = petTameableCount + petCompanionCount;
            int backpackCount = GetComponents<OGBackpack>(scene).Count;
            int mysticBookCount = GetComponents<OGMysticBook>(scene).Count;
            int storageCount = GetComponents<OGStorageChest>(scene).Count;
            int farmCount = GetComponents<OGFarmPlot>(scene).Count;
            int stationCount = GetComponents<OGCraftingStation>(scene).Count;
            int dungeonEntranceCount = GetComponents<OGDungeonEntrance>(scene).Count;
            int dungeonControllerCount = GetComponents<OGDungeonController>(scene).Count;
            int weaponCount = GetComponents<OGWeapon>(scene).Count;

            CheckMinimum(result, report, "Portal", portalCount, spec.MinPortals);
            CheckMinimum(result, report, "NPC", npcCount, spec.MinNpcs);
            CheckMinimum(result, report, "Enemy AI", enemyCount, spec.MinEnemies);
            CheckMinimum(result, report, "Resource Node", resourceCount, spec.MinResources);
            CheckMinimum(result, report, "Pickup Item", pickupCount, spec.MinPickups);
            CheckMinimum(result, report, "Pet", petCount, spec.MinPets);
            CheckMinimum(result, report, "Backpack", backpackCount, spec.MinBackpacks);
            CheckMinimum(result, report, "Mystic Book", mysticBookCount, spec.MinMysticBooks);
            CheckMinimum(result, report, "Storage Chest", storageCount, spec.MinStorageChests);
            CheckMinimum(result, report, "Farm Plot", farmCount, spec.MinFarmPlots);
            CheckMinimum(result, report, "Crafting Station", stationCount, spec.MinCraftingStations);
            CheckMinimum(result, report, "Dungeon Entrance", dungeonEntranceCount, spec.MinDungeonEntrances);

            if (spec.RequiresDungeonController) {
                CheckMinimum(result, report, "Dungeon Controller", dungeonControllerCount, 1);
            }

            ValidatePortals(result, report, spec.SceneName, GetComponents<OGScenePortal>(scene), knownScenes);
            ValidateWeapons(result, report, spec.SceneName, GetComponents<OGWeapon>(scene));
            ValidateBackpacks(result, report, spec.SceneName, GetComponents<OGBackpack>(scene));
            ValidatePickups(result, report, spec.SceneName, GetComponents<OGPickupItem>(scene));
            ValidateInteractionTriggers(result, report, spec.SceneName, GetComponents<OGInteractionTrigger>(scene));
            ValidateWorldLabels(result, report, spec.SceneName, worldLabels);
            ValidateGeneratedModelColliders(result, report, spec.SceneName, generatedRoot);

            if (missingScriptCount > 0) {
                AddError(result, report, "Missing Script count: " + missingScriptCount + ".");
            }

            if (missingReferenceCount > 0) {
                AddError(result, report, "Missing Reference count: " + missingReferenceCount + ".");
            }

            if (legacyTextMeshCount > 0) {
                AddError(result, report, "Legacy TextMesh count: " + legacyTextMeshCount + ". Generated scene labels must use TextMeshPro.");
            }

            if (tmpTextCount <= 0) {
                AddError(result, report, "No TextMeshPro text found. Generated scene labels should use TMP.");
            }

            report.AppendLine();
            report.AppendLine("Counts:");
            report.AppendLine();
            report.AppendLine("- GameObjects: " + allObjects.Count);
            report.AppendLine("- Spawn Points: " + spawnPoints.Count + " (`PlayerStart`: " + playerStartCount + ")");
            report.AppendLine("- Safety Floor Colliders: " + safetyFloorCount);
            report.AppendLine("- BNG Player Controller: " + (playerController != null ? "1" : "0"));
            report.AppendLine("- Portals: " + portalCount);
            report.AppendLine("- Dungeon Entrances: " + dungeonEntranceCount);
            report.AppendLine("- NPCs: " + npcCount);
            report.AppendLine("- Enemy AI: " + enemyCount);
            report.AppendLine("- Resource Nodes: " + resourceCount);
            report.AppendLine("- Pickup Items: " + pickupCount);
            report.AppendLine("- Pets: " + petCount);
            report.AppendLine("- Backpacks: " + backpackCount);
            report.AppendLine("- Mystic Books: " + mysticBookCount);
            report.AppendLine("- Storage Chests: " + storageCount);
            report.AppendLine("- Farm Plots: " + farmCount);
            report.AppendLine("- Crafting Stations: " + stationCount);
            report.AppendLine("- Dungeon Controllers: " + dungeonControllerCount);
            report.AppendLine("- Weapons: " + weaponCount);
            report.AppendLine("- Missing Scripts: " + missingScriptCount);
            report.AppendLine("- Missing References: " + missingReferenceCount);
            report.AppendLine("- TMP Texts: " + tmpTextCount);
            report.AppendLine("- World Labels: " + worldLabels.Count);
            report.AppendLine("- Legacy TextMesh: " + legacyTextMeshCount);
            report.AppendLine();
        }

        static void ValidateGeneratedModelColliders(ValidationRunResult result, StringBuilder report, string sceneName, OGGeneratedSceneRoot generatedRoot) {
            if (generatedRoot == null) {
                return;
            }

            int solidCount = 0;
            int boxCount = 0;
            int sphereCount = 0;
            int triggerCount = 0;
            int externalWeaponCount = 0;
            int bngPrefabCount = 0;

            foreach (var collider in generatedRoot.GetComponentsInChildren<Collider>(true)) {
                if (collider == null) {
                    continue;
                }

                if (OGBngPrefabColliderProtector.IsBngFrameworkPrefabInstance(collider.gameObject)) {
                    bngPrefabCount++;
                    continue;
                }

                if (collider.GetComponentInParent<OGBNGWeaponAdapter>(true) != null) {
                    externalWeaponCount++;
                    continue;
                }

                if (collider.isTrigger) {
                    triggerCount++;
                    continue;
                }

                solidCount++;
                if (collider is BoxCollider box) {
                    boxCount++;
                    ValidateBoxColliderFit(result, report, sceneName, box);
                    continue;
                }

                if (collider is SphereCollider && OGModelColliderUtility.IsVisibleUniformSphere(collider.gameObject)) {
                    sphereCount++;
                    continue;
                }

                AddError(result, report, sceneName + " model collider `" + GetHierarchyPath(collider.transform) + "` uses `" + collider.GetType().Name + "`. Non-sphere visible models must use `BoxCollider`.");
            }

            report.AppendLine("- Model Colliders: solid " + solidCount + ", box " + boxCount + ", uniform sphere " + sphereCount + ", triggers skipped " + triggerCount + ", BNG weapon skipped " + externalWeaponCount + ", BNG prefab skipped " + bngPrefabCount);
        }

        static void ValidateBoxColliderFit(ValidationRunResult result, StringBuilder report, string sceneName, BoxCollider box) {
            if (box == null || box.isTrigger) {
                return;
            }

            if (!OGModelColliderUtility.TryGetVisibleLocalBounds(box.gameObject, out var bounds)) {
                return;
            }

            Vector3 expectedCenter = bounds.center;
            Vector3 expectedSize = new Vector3(
                Mathf.Max(Mathf.Abs(bounds.size.x), MinimumBoxColliderThickness),
                Mathf.Max(Mathf.Abs(bounds.size.y), MinimumBoxColliderThickness),
                Mathf.Max(Mathf.Abs(bounds.size.z), MinimumBoxColliderThickness));

            if (Vector3.Distance(box.center, expectedCenter) > ColliderFitTolerance) {
                AddError(result, report, sceneName + " BoxCollider center is not fitted on `" + GetHierarchyPath(box.transform) + "`.");
            }

            if (Mathf.Abs(box.size.x - expectedSize.x) > ColliderFitTolerance
                || Mathf.Abs(box.size.y - expectedSize.y) > ColliderFitTolerance
                || Mathf.Abs(box.size.z - expectedSize.z) > ColliderFitTolerance) {
                AddError(result, report, sceneName + " BoxCollider size is not fitted on `" + GetHierarchyPath(box.transform) + "`.");
            }
        }

        static string GetHierarchyPath(Transform transform) {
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

        static void ValidatePortals(ValidationRunResult result, StringBuilder report, string sceneName, List<OGScenePortal> portals, HashSet<string> knownScenes) {
            foreach (var portal in portals) {
                if (portal == null) {
                    continue;
                }

                if (string.IsNullOrEmpty(portal.targetSceneName)) {
                    AddError(result, report, sceneName + " portal `" + portal.name + "` has empty targetSceneName.");
                    continue;
                }

                if (!knownScenes.Contains(portal.targetSceneName)) {
                    AddError(result, report, sceneName + " portal `" + portal.name + "` targets unknown scene `" + portal.targetSceneName + "`.");
                }

                if (string.IsNullOrEmpty(portal.targetSpawnId)) {
                    AddWarning(result, report, sceneName + " portal `" + portal.name + "` has empty targetSpawnId.");
                }

                if (portal.autoTeleportOnEnter) {
                    AddError(result, report, sceneName + " portal `" + portal.name + "` teleports without click confirmation.");
                }

                if (portal.confirmDistance < 1f) {
                    AddWarning(result, report, sceneName + " portal `" + portal.name + "` confirmDistance is short: " + portal.confirmDistance.ToString("0.00") + "m.");
                }

                if (portal.teleportCooldownSeconds < 0.5f) {
                    AddWarning(result, report, sceneName + " portal `" + portal.name + "` teleport cooldown is short: " + portal.teleportCooldownSeconds.ToString("0.00") + "s.");
                }
            }
        }

        static void ValidateWeapons(ValidationRunResult result, StringBuilder report, string sceneName, List<OGWeapon> weapons) {
            foreach (var weapon in weapons) {
                if (weapon == null) {
                    continue;
                }

                var grab = weapon.GetComponent<Grabbable>();
                if (grab == null) {
                    AddError(result, report, sceneName + " weapon `" + weapon.name + "` is missing `Grabbable`.");
                    continue;
                }

                if (!grab.MakeChildCollidersGrabbable && weapon.GetComponentsInChildren<GrabbableChild>(true).Length == 0) {
                    AddError(result, report, sceneName + " weapon `" + weapon.name + "` has no grabbable child colliders.");
                }

                if (weapon.GetComponentsInChildren<OGWeaponHitbox>(true).Length == 0) {
                    AddError(result, report, sceneName + " weapon `" + weapon.name + "` has no `OGWeaponHitbox`.");
                }
            }
        }

        static void ValidateBackpacks(ValidationRunResult result, StringBuilder report, string sceneName, List<OGBackpack> backpacks) {
            foreach (var backpack in backpacks) {
                if (backpack == null) {
                    continue;
                }

                if (backpack.GetComponent<Grabbable>() == null) {
                    AddError(result, report, sceneName + " backpack `" + backpack.name + "` is missing `Grabbable`.");
                }

                if (backpack.GetComponentInChildren<OGBackpackDepositZone>(true) == null) {
                    AddError(result, report, sceneName + " backpack `" + backpack.name + "` has no deposit zone.");
                }

                if (backpack.slotRoot == null) {
                    AddError(result, report, sceneName + " backpack `" + backpack.name + "` has no slotRoot.");
                }
            }
        }

        static void ValidatePickups(ValidationRunResult result, StringBuilder report, string sceneName, List<OGPickupItem> pickups) {
            foreach (var pickup in pickups) {
                if (pickup == null || !pickup.makeGrabbable) {
                    continue;
                }

                if (pickup.GetComponent<Grabbable>() == null) {
                    AddError(result, report, sceneName + " pickup `" + pickup.name + "` is configured grabbable but has no `Grabbable`.");
                }
            }
        }

        static void ValidateInteractionTriggers(ValidationRunResult result, StringBuilder report, string sceneName, List<OGInteractionTrigger> triggers) {
            foreach (var trigger in triggers) {
                if (trigger == null) {
                    continue;
                }

                var colliders = trigger.GetComponents<Collider>();
                if (colliders.Length == 0) {
                    AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` has no collider.");
                    continue;
                }

                var targetObject = trigger.target != null ? trigger.target.gameObject : null;
                int boxCount = 0;
                int sphereCount = 0;
                foreach (var collider in colliders) {
                    if (collider == null) {
                        continue;
                    }

                    if (!collider.isTrigger) {
                        AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` collider is not trigger.");
                    }

                    if (collider is BoxCollider box) {
                        boxCount++;
                        if (box.size.x <= 0f || box.size.y <= 0f || box.size.z <= 0f) {
                            AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` has an invalid BoxCollider size.");
                        }
                    }
                    else if (collider is SphereCollider) {
                        sphereCount++;
                        if (targetObject == null || !OGModelColliderUtility.IsVisibleUniformSphere(targetObject)) {
                            AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` uses SphereCollider on a non-sphere target.");
                        }
                    }
                    else {
                        AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` uses unsupported collider `" + collider.GetType().Name + "`.");
                    }
                }

                if (boxCount > 0 && sphereCount > 0) {
                    AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` mixes BoxCollider and SphereCollider.");
                }

                if (sphereCount > 1) {
                    AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` has more than one SphereCollider.");
                }

                if (boxCount > Mathf.Clamp(trigger.maxCompositeBoxColliders, 1, 5)) {
                    AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` has too many BoxColliders: " + boxCount + ".");
                }

                Vector3 scale = trigger.transform.lossyScale;
                float min = Mathf.Max(0.0001f, Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                float max = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                if (max / min > 1.2f) {
                    AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` is non-uniformly scaled. World scale: " + scale.ToString("0.00") + ".");
                }

                if (trigger.GetComponent<Rigidbody>() == null) {
                    AddError(result, report, sceneName + " interaction trigger `" + trigger.name + "` has no kinematic Rigidbody.");
                }
            }
        }

        static void ValidateWorldLabels(ValidationRunResult result, StringBuilder report, string sceneName, List<TextMeshPro> labels) {
            if (labels.Count <= 0) {
                AddError(result, report, sceneName + " has no world TextMeshPro labels.");
                return;
            }

            foreach (var label in labels) {
                if (label == null) {
                    continue;
                }

                var parent = label.transform.parent;
                if (parent == null || parent.name != "OG_WorldLabels") {
                    AddError(result, report, sceneName + " world label `" + label.name + "` is not parented under `OG_WorldLabels`; it may inherit model scale and become distorted.");
                }

                Vector3 scale = label.transform.lossyScale;
                float min = Mathf.Max(0.0001f, Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                float max = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                if (max / min > MaximumWorldLabelScaleRatio) {
                    AddError(result, report, sceneName + " world label `" + label.name + "` has non-uniform world scale " + scale.ToString("0.00") + ".");
                }

                Vector2 boxSize = label.rectTransform.sizeDelta;
                if (boxSize.x < MinimumWorldLabelBoxWidth || boxSize.y < MinimumWorldLabelBoxHeight) {
                    AddError(result, report, sceneName + " world label `" + label.name + "` text box is too small: " + boxSize.ToString("0.00") + ".");
                }

                if (!label.enableWordWrapping) {
                    AddError(result, report, sceneName + " world label `" + label.name + "` has word wrapping disabled.");
                }
            }
        }

        static void ValidateSpawnHeights(ValidationRunResult result, StringBuilder report, string sceneName, List<OGSpawnPoint> spawnPoints) {
            foreach (var spawn in spawnPoints) {
                if (spawn == null) {
                    continue;
                }

                if (spawn.transform.position.y < MinimumPlayerSpawnY) {
                    AddError(result, report, sceneName + " spawn `" + spawn.spawnId + "` is too low. Expected y >= " + MinimumPlayerSpawnY.ToString("0.00") + ", got " + spawn.transform.position.y.ToString("0.00") + ".");
                }
            }
        }

        static void ValidatePlayerStartPlacement(ValidationRunResult result, StringBuilder report, string sceneName, List<OGSpawnPoint> spawnPoints, List<OGScenePortal> portals) {
            OGSpawnPoint playerStart = null;
            foreach (var spawn in spawnPoints) {
                if (spawn != null && spawn.spawnId == "PlayerStart") {
                    playerStart = spawn;
                    break;
                }
            }

            if (playerStart == null) {
                return;
            }

            foreach (var portal in portals) {
                if (portal == null) {
                    continue;
                }

                float distance = FlatDistance(playerStart.transform.position, portal.transform.position);
                if (distance < MinimumPlayerStartPortalDistance) {
                    if (IsAuthoredPlayerStartPortalException(sceneName, portal)) {
                        continue;
                    }

                    AddError(result, report, sceneName + " PlayerStart is too close to portal `" + portal.name + "`: " + distance.ToString("0.00") + "m.");
                }
            }

            foreach (var spawn in spawnPoints) {
                if (spawn == null || spawn == playerStart) {
                    continue;
                }

                float distance = FlatDistance(playerStart.transform.position, spawn.transform.position);
                if (distance < MinimumPlayerStartOtherSpawnDistance) {
                    if (IsAuthoredPlayerStartSpawnException(sceneName, spawn)) {
                        continue;
                    }

                    AddError(result, report, sceneName + " PlayerStart overlaps arrival spawn `" + spawn.spawnId + "`: " + distance.ToString("0.00") + "m.");
                }
            }
        }

        static bool IsAuthoredPlayerStartPortalException(string sceneName, OGScenePortal portal) {
            if (portal == null) {
                return false;
            }

            // 用户手调锁定：新手村从家园来时落在南侧入口，回家门也在这一组动线附近。
            return sceneName == "OG_02_NewbieVillage"
                && portal.targetSceneName == "OG_01_HomeMeadow"
                && portal.targetSpawnId == "FromVillage";
        }

        static bool IsAuthoredPlayerStartSpawnException(string sceneName, OGSpawnPoint spawn) {
            if (spawn == null) {
                return false;
            }

            // 用户手调锁定：新手村首次测试起点与“来自家园”的叙事入口基本重合。
            return sceneName == "OG_02_NewbieVillage" && spawn.spawnId == "FromHome";
        }

        static float FlatDistance(Vector3 a, Vector3 b) {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        static void ValidatePlayerFallSafety(ValidationRunResult result, StringBuilder report, string sceneName, BNGPlayerController playerController) {
            if (playerController == null) {
                return;
            }

            if (playerController.transform.position.y < MinimumPlayerSpawnY) {
                AddError(result, report, sceneName + " BNG player is too low. Expected y >= " + MinimumPlayerSpawnY.ToString("0.00") + ", got " + playerController.transform.position.y.ToString("0.00") + ".");
            }

            if (playerController.MinElevation > -4.5f) {
                AddError(result, report, sceneName + " BNG player MinElevation is too low-risk for fall reset. Expected <= -4.50, got " + playerController.MinElevation.ToString("0.00") + ".");
            }

            var characterController = playerController.GetComponent<CharacterController>();
            if (characterController != null &&
                !OGBngPrefabColliderProtector.IsBngFrameworkPrefabInstance(characterController.gameObject) &&
                characterController.skinWidth < 0.02f) {
                AddWarning(result, report, sceneName + " CharacterController skinWidth is very small. Expected >= 0.02, got " + characterController.skinWidth.ToString("0.000") + ".");
            }
        }

        static void ValidateMovementTuning(ValidationRunResult result, StringBuilder report, string sceneName, BNGPlayerController playerController, OGPlayerMovementTuner tuner) {
            if (tuner == null) {
                return;
            }

            if (tuner.movementSpeed < MinimumMovementSpeed) {
                AddError(result, report, sceneName + " movement tuner speed is too slow. Expected >= " + MinimumMovementSpeed.ToString("0.00") + ", got " + tuner.movementSpeed.ToString("0.00") + ".");
            }

            if (tuner.sprintSpeed < MinimumSprintSpeed) {
                AddError(result, report, sceneName + " movement tuner sprint is too slow. Expected >= " + MinimumSprintSpeed.ToString("0.00") + ", got " + tuner.sprintSpeed.ToString("0.00") + ".");
            }

            if (tuner.strafeSpeed < MinimumStrafeSpeed) {
                AddError(result, report, sceneName + " movement tuner strafe is too slow. Expected >= " + MinimumStrafeSpeed.ToString("0.00") + ", got " + tuner.strafeSpeed.ToString("0.00") + ".");
            }

            SmoothLocomotion locomotion = null;
            if (playerController != null) {
                locomotion = playerController.GetComponent<SmoothLocomotion>();
                if (locomotion == null) {
                    locomotion = playerController.GetComponentInChildren<SmoothLocomotion>(true);
                }

                if (locomotion == null) {
                    locomotion = playerController.GetComponentInParent<SmoothLocomotion>();
                }
            }

            if (locomotion == null) {
                AddWarning(result, report, sceneName + " has no `SmoothLocomotion` found near the player controller.");
                return;
            }

            if (locomotion.MovementSpeed < MinimumMovementSpeed) {
                AddError(result, report, sceneName + " SmoothLocomotion MovementSpeed is too slow. Expected >= " + MinimumMovementSpeed.ToString("0.00") + ", got " + locomotion.MovementSpeed.ToString("0.00") + ".");
            }

            if (locomotion.SprintSpeed < MinimumSprintSpeed) {
                AddError(result, report, sceneName + " SmoothLocomotion SprintSpeed is too slow. Expected >= " + MinimumSprintSpeed.ToString("0.00") + ", got " + locomotion.SprintSpeed.ToString("0.00") + ".");
            }

            if (locomotion.StrafeSpeed < MinimumStrafeSpeed) {
                AddError(result, report, sceneName + " SmoothLocomotion StrafeSpeed is too slow. Expected >= " + MinimumStrafeSpeed.ToString("0.00") + ", got " + locomotion.StrafeSpeed.ToString("0.00") + ".");
            }
        }

        static int CountSafetyFloorColliders(List<GameObject> objects) {
            int count = 0;
            foreach (var go in objects) {
                if (go == null || !go.name.EndsWith("_SafetyCollider", StringComparison.Ordinal)) {
                    continue;
                }

                if (go.GetComponent<Collider>() != null) {
                    count++;
                }
            }

            return count;
        }

        static List<GameObject> CollectObjects(Scene scene) {
            var objects = new List<GameObject>();
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>()) {
                if (go != null && go.scene == scene) {
                    objects.Add(go);
                }
            }
            return objects;
        }

        static List<GameObject> CollectObjects(GameObject[] roots) {
            var objects = new List<GameObject>();
            foreach (var root in roots) {
                if (root == null) {
                    continue;
                }

                CollectObject(root.transform, objects);
            }
            return objects;
        }

        static void CollectObject(Transform transform, List<GameObject> objects) {
            objects.Add(transform.gameObject);
            for (int i = 0; i < transform.childCount; i++) {
                CollectObject(transform.GetChild(i), objects);
            }
        }

        static T FindFirst<T>(GameObject[] roots) where T : Component {
            foreach (var root in roots) {
                if (root == null) {
                    continue;
                }

                var component = root.GetComponentInChildren<T>(true);
                if (component != null) {
                    return component;
                }
            }
            return null;
        }

        static T FindFirst<T>(Scene scene) where T : Component {
            foreach (var component in Resources.FindObjectsOfTypeAll<T>()) {
                if (component != null && component.gameObject.scene == scene) {
                    return component;
                }
            }
            return null;
        }

        static List<T> GetComponents<T>(GameObject[] roots) where T : Component {
            var components = new List<T>();
            foreach (var root in roots) {
                if (root == null) {
                    continue;
                }

                components.AddRange(root.GetComponentsInChildren<T>(true));
            }
            return components;
        }

        static List<T> GetComponents<T>(Scene scene) where T : Component {
            var components = new List<T>();
            foreach (var component in Resources.FindObjectsOfTypeAll<T>()) {
                if (component != null && component.gameObject.scene == scene) {
                    components.Add(component);
                }
            }
            return components;
        }

        static GameObject FindRootByName(GameObject[] roots, string name) {
            foreach (var root in roots) {
                if (root != null && root.name == name) {
                    return root;
                }
            }
            return null;
        }

        static int CountMissingScripts(List<GameObject> objects) {
            int count = 0;
            foreach (var go in objects) {
                count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            }
            return count;
        }

        static int CountMissingReferences(List<GameObject> objects, ValidationRunResult result, StringBuilder report, string sceneName) {
            int count = 0;
            foreach (var go in objects) {
                var components = go.GetComponents<Component>();
                foreach (var component in components) {
                    if (component == null) {
                        continue;
                    }

                    SerializedObject serializedObject = null;
                    try {
                        serializedObject = new SerializedObject(component);
                    }
                    catch {
                        continue;
                    }

                    var property = serializedObject.GetIterator();
                    bool enterChildren = true;
                    while (property.NextVisible(enterChildren)) {
                        enterChildren = false;
                        if (property.propertyType != SerializedPropertyType.ObjectReference) {
                            continue;
                        }

                        if (property.objectReferenceValue == null && property.objectReferenceInstanceIDValue != 0) {
                            count++;
                            AddWarning(result, report, sceneName + " missing reference on `" + go.name + "` component `" + component.GetType().Name + "` property `" + property.propertyPath + "`.");
                        }
                    }
                }
            }
            return count;
        }

        static void CheckRequiredObject(ValidationRunResult result, StringBuilder report, bool condition, string objectName) {
            if (!condition) {
                AddError(result, report, "Missing required object or component: " + objectName + ".");
            }
        }

        static void CheckMinimum(ValidationRunResult result, StringBuilder report, string label, int actual, int required) {
            if (required <= 0) {
                return;
            }

            if (actual < required) {
                AddError(result, report, label + " count too low. Expected at least " + required + ", got " + actual + ".");
            }
        }

        static void AddError(ValidationRunResult result, StringBuilder report, string message) {
            result.ErrorCount++;
            report.AppendLine("- ERROR: " + message);
        }

        static void AddWarning(ValidationRunResult result, StringBuilder report, string message) {
            result.WarningCount++;
            report.AppendLine("- WARNING: " + message);
        }

        class ValidationRunResult {
            public int ErrorCount;
            public int WarningCount;
            public int SceneCount;
        }

        class SceneCheckSpec {
            public readonly string Key;
            public readonly string SceneName;
            public readonly int MinPortals;
            public readonly int MinNpcs;
            public readonly int MinEnemies;
            public readonly int MinResources;
            public readonly int MinPickups;
            public readonly int MinPets;
            public readonly int MinBackpacks;
            public readonly int MinMysticBooks;
            public readonly int MinStorageChests;
            public readonly int MinFarmPlots;
            public readonly int MinCraftingStations;
            public readonly int MinDungeonEntrances;
            public readonly bool RequiresDungeonController;

            public SceneCheckSpec(string key, string sceneName, int minPortals, int minNpcs, int minEnemies, int minResources, int minPickups, int minPets, int minBackpacks, int minMysticBooks, int minStorageChests, int minFarmPlots, int minCraftingStations, int minDungeonEntrances, bool requiresDungeonController) {
                Key = key;
                SceneName = sceneName;
                MinPortals = minPortals;
                MinNpcs = minNpcs;
                MinEnemies = minEnemies;
                MinResources = minResources;
                MinPickups = minPickups;
                MinPets = minPets;
                MinBackpacks = minBackpacks;
                MinMysticBooks = minMysticBooks;
                MinStorageChests = minStorageChests;
                MinFarmPlots = minFarmPlots;
                MinCraftingStations = minCraftingStations;
                MinDungeonEntrances = minDungeonEntrances;
                RequiresDungeonController = requiresDungeonController;
            }
        }
    }
}
