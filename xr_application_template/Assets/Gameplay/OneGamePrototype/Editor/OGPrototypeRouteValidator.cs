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

    public static class OGPrototypeRouteValidator {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string ReportPath = DataPath + "/OG_GreyboxRouteReport.md";
        const float MinimumArrivalPortalDistance = 3.4f;
        const float MaximumArrivalReversePortalDistance = 6.5f;
        const float ArrivalConfirmDistanceBuffer = 0.35f;
        const float MinimumArrivalFocusDot = 0.55f;
        const float MaximumReversePortalFacingDot = 0.35f;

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

        static readonly RouteStep[] FirstHourRoute = {
            new RouteStep("教学场进入家园", "OG_00_TutorialTraining", "OG_01_HomeMeadow", "FromTutorial"),
            new RouteStep("家园进入新手村", "OG_01_HomeMeadow", "OG_02_NewbieVillage", "FromHome"),
            new RouteStep("新手村进入晨风森林", "OG_02_NewbieVillage", "OG_03_DawnwindForest", "FromVillage"),
            new RouteStep("晨风森林进入毒蛛洞", "OG_03_DawnwindForest", "OG_Dungeon_SpiderCave", "FromForest"),
            new RouteStep("毒蛛洞返回晨风森林", "OG_Dungeon_SpiderCave", "OG_03_DawnwindForest", "FromSpiderCave")
        };

        static readonly RouteStep[] ExtendedRoute = {
            new RouteStep("晨风森林返回新手村", "OG_03_DawnwindForest", "OG_02_NewbieVillage", "FromForest"),
            new RouteStep("新手村进入黑石矿道", "OG_02_NewbieVillage", "OG_04_BlackstoneMine", "FromVillage"),
            new RouteStep("黑石矿道进入黑石深层", "OG_04_BlackstoneMine", "OG_Dungeon_BlackstoneDeep", "FromMine"),
            new RouteStep("黑石深层返回黑石矿道", "OG_Dungeon_BlackstoneDeep", "OG_04_BlackstoneMine", "FromBlackstoneDeep")
        };

        [MenuItem("OneGame/Prototype/Validate 1.0 Route")]
        public static void ValidateRouteMenu() {
            var result = RunValidation();
            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame route validation failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame route validation passed. See " + ReportPath);
            }
        }

        public static void ValidateRouteBatch() {
            var result = RunValidation();
            if (result.ErrorCount > 0) {
                throw new Exception("OneGame route validation failed with " + result.ErrorCount + " errors. See " + ReportPath);
            }
        }

        static RouteValidationResult RunValidation() {
            Directory.CreateDirectory(DataPath);

            var result = new RouteValidationResult();
            var report = new StringBuilder();
            var snapshots = LoadSnapshots();

            report.AppendLine("# OneGame 1.0 Greybox Route Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();

            ValidateBuildSettings(result, report);
            ValidateAllPortalTargets(result, report, snapshots);
            ValidateRoute("First Hour Route", FirstHourRoute, result, report, snapshots);
            ValidateRoute("Second Chapter Entry Route", ExtendedRoute, result, report, snapshots);

            report.AppendLine("## Scene Portal Summary");
            report.AppendLine();
            foreach (var sceneName in SceneNames) {
                if (!snapshots.TryGetValue(sceneName, out var snapshot)) {
                    continue;
                }

                report.AppendLine("### " + sceneName);
                report.AppendLine();
                report.AppendLine("- Spawn points: " + string.Join(", ", snapshot.SpawnIds));
                report.AppendLine("- Portals: " + snapshot.Portals.Count);
                foreach (var portal in snapshot.Portals) {
                    report.AppendLine("  - `" + portal.Name + "` -> `" + portal.TargetSceneName + "` / `" + portal.TargetSpawnId + "`");
                }
                report.AppendLine();
            }

            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.ErrorCount);
            report.AppendLine("- Warnings: " + result.WarningCount);
            report.AppendLine("- Routes checked: " + result.RouteCount);
            report.AppendLine("- Route steps checked: " + result.RouteStepCount);
            report.AppendLine("- Scenes checked: " + snapshots.Count);
            report.AppendLine();

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();

            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame route validation failed. Errors: " + result.ErrorCount + ", warnings: " + result.WarningCount);
            }
            else {
                Debug.Log("OneGame route validation passed. Warnings: " + result.WarningCount);
            }

            return result;
        }

        static Dictionary<string, SceneSnapshot> LoadSnapshots() {
            var snapshots = new Dictionary<string, SceneSnapshot>();
            foreach (var sceneName in SceneNames) {
                string path = ScenesPath + "/" + sceneName + ".unity";
                var snapshot = new SceneSnapshot(sceneName, path);
                snapshots[sceneName] = snapshot;

                if (!File.Exists(path)) {
                    snapshot.Missing = true;
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                snapshot.Valid = scene.IsValid();
                if (!snapshot.Valid) {
                    continue;
                }

                foreach (var spawn in FindSceneComponents<OGSpawnPoint>(scene)) {
                    if (spawn != null && !string.IsNullOrEmpty(spawn.spawnId)) {
                        snapshot.SpawnIds.Add(spawn.spawnId);
                        snapshot.SpawnPositions[spawn.spawnId] = spawn.transform.position;
                        snapshot.SpawnRotations[spawn.spawnId] = spawn.transform.rotation;
                    }
                }

                foreach (var portal in FindSceneComponents<OGScenePortal>(scene)) {
                    if (portal == null) {
                        continue;
                    }

                    snapshot.Portals.Add(new PortalSnapshot(
                        portal.name,
                        portal.targetSceneName,
                        string.IsNullOrEmpty(portal.targetSpawnId) ? "PlayerStart" : portal.targetSpawnId,
                        portal.transform.position,
                        portal.confirmDistance,
                        portal is OGDungeonEntrance
                    ));
                }
            }
            return snapshots;
        }

        static List<T> FindSceneComponents<T>(Scene scene) where T : Component {
            var components = new List<T>();
            foreach (var component in Resources.FindObjectsOfTypeAll<T>()) {
                if (component != null && component.gameObject.scene == scene) {
                    components.Add(component);
                }
            }
            return components;
        }

        static void ValidateBuildSettings(RouteValidationResult result, StringBuilder report) {
            report.AppendLine("## Build Settings");
            report.AppendLine();

            var buildScenes = new HashSet<string>();
            foreach (var scene in EditorBuildSettings.scenes) {
                if (scene != null && !string.IsNullOrEmpty(scene.path)) {
                    buildScenes.Add(Path.GetFileNameWithoutExtension(scene.path));
                }
            }

            foreach (var sceneName in SceneNames) {
                if (!buildScenes.Contains(sceneName)) {
                    AddError(result, report, "Build Settings missing scene `" + sceneName + "`.");
                }
            }

            if (result.ErrorCount == 0) {
                report.AppendLine("- OK: all route scenes are present in Build Settings.");
            }
            report.AppendLine();
        }

        static void ValidateAllPortalTargets(RouteValidationResult result, StringBuilder report, Dictionary<string, SceneSnapshot> snapshots) {
            report.AppendLine("## Global Portal Target Check");
            report.AppendLine();

            int errorStart = result.ErrorCount;
            foreach (var pair in snapshots) {
                var source = pair.Value;
                if (source.Missing) {
                    AddError(result, report, "Scene file missing: `" + source.Path + "`.");
                    continue;
                }

                if (!source.Valid) {
                    AddError(result, report, "Scene could not be opened: `" + source.Path + "`.");
                    continue;
                }

                foreach (var portal in source.Portals) {
                    if (string.IsNullOrEmpty(portal.TargetSceneName)) {
                        AddError(result, report, source.SceneName + " portal `" + portal.Name + "` has empty target scene.");
                        continue;
                    }

                    if (!snapshots.TryGetValue(portal.TargetSceneName, out var target)) {
                        AddError(result, report, source.SceneName + " portal `" + portal.Name + "` targets unknown scene `" + portal.TargetSceneName + "`.");
                        continue;
                    }

                    if (!target.SpawnIds.Contains(portal.TargetSpawnId)) {
                        AddError(result, report, source.SceneName + " portal `" + portal.Name + "` targets `" + portal.TargetSceneName + "` spawn `" + portal.TargetSpawnId + "`, but that spawn does not exist.");
                        continue;
                    }

                    ValidateArrivalSpawnPlacement(result, report, source, portal, target);
                }
            }

            if (result.ErrorCount == errorStart) {
                report.AppendLine("- OK: all portal target scenes, spawn points, and arrival offsets are valid.");
            }
            report.AppendLine();
        }

        static void ValidateArrivalSpawnPlacement(RouteValidationResult result, StringBuilder report, SceneSnapshot source, PortalSnapshot portal, SceneSnapshot target) {
            int errorStart = result.ErrorCount;

            if (!target.SpawnPositions.TryGetValue(portal.TargetSpawnId, out var arrivalPosition)) {
                AddError(result, report, source.SceneName + " portal `" + portal.Name + "` targets `" + target.SceneName + "` spawn `" + portal.TargetSpawnId + "`, but that spawn has no recorded position.");
                return;
            }

            foreach (var targetPortal in target.Portals) {
                float distance = FlatDistance(arrivalPosition, targetPortal.Position);
                float minimumDistance = Mathf.Max(MinimumArrivalPortalDistance, targetPortal.ConfirmDistance + ArrivalConfirmDistanceBuffer);
                if (distance < minimumDistance) {
                    if (IsAuthoredArrivalPortalDistanceException(source, portal, target, targetPortal)) {
                        continue;
                    }

                    AddError(result, report, source.SceneName + " portal `" + portal.Name + "` lands at `" + target.SceneName + "/" + portal.TargetSpawnId + "`, only " + FormatDistance(distance) + "m from target scene portal `" + targetPortal.Name + "`. Minimum safe distance is " + FormatDistance(minimumDistance) + "m.");
                }
            }

            var reversePortal = target.FindReversePortal(source.SceneName);
            if (reversePortal == null) {
                AddError(result, report, source.SceneName + " portal `" + portal.Name + "` lands in `" + target.SceneName + "`, but no reverse portal back to `" + source.SceneName + "` exists.");
                return;
            }

            float reverseDistance = FlatDistance(arrivalPosition, reversePortal.Position);
            if (reverseDistance > MaximumArrivalReversePortalDistance) {
                AddError(result, report, source.SceneName + " portal `" + portal.Name + "` lands at `" + target.SceneName + "/" + portal.TargetSpawnId + "`, but that spawn is " + FormatDistance(reverseDistance) + "m from reverse portal `" + reversePortal.Name + "`. Maximum designed distance is " + FormatDistance(MaximumArrivalReversePortalDistance) + "m.");
            }

            ValidateArrivalFacing(result, report, source, portal, target, arrivalPosition, reversePortal);

            if (result.ErrorCount == errorStart) {
                report.AppendLine("- OK: " + source.SceneName + " portal `" + portal.Name + "` lands at `" + target.SceneName + "/" + portal.TargetSpawnId + "`, " + FormatDistance(reverseDistance) + "m from reverse portal `" + reversePortal.Name + "`, facing scene content.");
            }
        }

        static bool IsAuthoredArrivalPortalDistanceException(SceneSnapshot source, PortalSnapshot portal, SceneSnapshot target, PortalSnapshot targetPortal) {
            if (source == null || portal == null || target == null || targetPortal == null) {
                return false;
            }

            // 用户手调锁定：家园进入新手村时落在南侧入口，回家门也在同一入口组内。
            return source.SceneName == "OG_01_HomeMeadow"
                && target.SceneName == "OG_02_NewbieVillage"
                && portal.TargetSpawnId == "FromHome"
                && targetPortal.TargetSceneName == "OG_01_HomeMeadow"
                && targetPortal.TargetSpawnId == "FromVillage";
        }

        static void ValidateArrivalFacing(RouteValidationResult result, StringBuilder report, SceneSnapshot source, PortalSnapshot portal, SceneSnapshot target, Vector3 arrivalPosition, PortalSnapshot reversePortal) {
            if (!target.SpawnRotations.TryGetValue(portal.TargetSpawnId, out var arrivalRotation)) {
                AddError(result, report, source.SceneName + " portal `" + portal.Name + "` targets `" + target.SceneName + "/" + portal.TargetSpawnId + "`, but that spawn has no recorded rotation.");
                return;
            }

            if (!TryGetArrivalFocus(target.SceneName, portal.TargetSpawnId, out var sceneFocus)) {
                AddError(result, report, target.SceneName + "/" + portal.TargetSpawnId + " has no story-facing focus point in route validation.");
                return;
            }

            Vector3 forward = arrivalRotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude <= 0.0001f) {
                AddError(result, report, target.SceneName + "/" + portal.TargetSpawnId + " has invalid flat forward direction.");
                return;
            }

            forward.Normalize();
            float focusDot = Vector3.Dot(forward, FlatDirection(arrivalPosition, sceneFocus));
            if (focusDot < MinimumArrivalFocusDot) {
                AddError(result, report, target.SceneName + "/" + portal.TargetSpawnId + " faces away from its scene content focus. Dot: " + FormatDot(focusDot) + ".");
            }

            float reverseDot = Vector3.Dot(forward, FlatDirection(arrivalPosition, reversePortal.Position));
            if (reverseDot > MaximumReversePortalFacingDot) {
                AddError(result, report, target.SceneName + "/" + portal.TargetSpawnId + " faces too closely toward reverse portal `" + reversePortal.Name + "`. Dot: " + FormatDot(reverseDot) + ".");
            }
        }

        static bool TryGetArrivalFocus(string sceneName, string spawnId, out Vector3 focus) {
            focus = Vector3.zero;
            switch (sceneName) {
                case "OG_00_TutorialTraining":
                    focus = new Vector3(0f, 0f, 8f);
                    return true;
                case "OG_01_HomeMeadow":
                    focus = new Vector3(-7f, 0f, -3f);
                    return true;
                case "OG_02_NewbieVillage":
                    focus = new Vector3(0f, 0f, 8f);
                    return true;
                case "OG_03_DawnwindForest":
                    focus = spawnId == "FromVillage" ? new Vector3(0f, 0f, 18f) : new Vector3(0f, 0f, 6f);
                    return true;
                case "OG_04_BlackstoneMine":
                    focus = spawnId == "FromVillage" ? new Vector3(0f, 0f, 18f) : new Vector3(-3f, 0f, 2f);
                    return true;
                case "OG_Dungeon_SpiderCave":
                case "OG_Dungeon_WolfDen":
                case "OG_Dungeon_GuardianOutpost":
                case "OG_Dungeon_BlackstoneDeep":
                    focus = new Vector3(0f, 0f, 8f);
                    return true;
                default:
                    return false;
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b) {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        static Vector3 FlatDirection(Vector3 from, Vector3 to) {
            Vector3 direction = to - from;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f) {
                return Vector3.forward;
            }

            return direction.normalized;
        }

        static string FormatDistance(float distance) {
            return distance.ToString("0.00");
        }

        static string FormatDot(float dot) {
            return dot.ToString("0.00");
        }

        static void ValidateRoute(string title, RouteStep[] steps, RouteValidationResult result, StringBuilder report, Dictionary<string, SceneSnapshot> snapshots) {
            result.RouteCount++;
            report.AppendLine("## " + title);
            report.AppendLine();

            int errorStart = result.ErrorCount;
            foreach (var step in steps) {
                result.RouteStepCount++;
                if (!snapshots.TryGetValue(step.FromSceneName, out var source)) {
                    AddError(result, report, step.Label + ": source scene missing from snapshot `" + step.FromSceneName + "`.");
                    continue;
                }

                if (!snapshots.TryGetValue(step.ToSceneName, out var target)) {
                    AddError(result, report, step.Label + ": target scene missing from snapshot `" + step.ToSceneName + "`.");
                    continue;
                }

                if (!target.SpawnIds.Contains(step.TargetSpawnId)) {
                    AddError(result, report, step.Label + ": target spawn `" + step.TargetSpawnId + "` missing in `" + step.ToSceneName + "`.");
                    continue;
                }

                var portal = source.FindPortal(step.ToSceneName, step.TargetSpawnId);
                if (portal == null) {
                    AddError(result, report, step.Label + ": no portal from `" + step.FromSceneName + "` to `" + step.ToSceneName + "` / `" + step.TargetSpawnId + "`.");
                    continue;
                }

                report.AppendLine("- OK: " + step.Label + " via `" + portal.Name + "`.");
            }

            if (result.ErrorCount == errorStart) {
                report.AppendLine();
                report.AppendLine("- OK: route complete.");
            }
            report.AppendLine();
        }

        static void AddError(RouteValidationResult result, StringBuilder report, string message) {
            result.ErrorCount++;
            report.AppendLine("- ERROR: " + message);
        }

        class RouteValidationResult {
            public int ErrorCount;
            public int WarningCount;
            public int RouteCount;
            public int RouteStepCount;
        }

        class SceneSnapshot {
            public readonly string SceneName;
            public readonly string Path;
            public bool Missing;
            public bool Valid;
            public readonly HashSet<string> SpawnIds = new HashSet<string>();
            public readonly Dictionary<string, Vector3> SpawnPositions = new Dictionary<string, Vector3>();
            public readonly Dictionary<string, Quaternion> SpawnRotations = new Dictionary<string, Quaternion>();
            public readonly List<PortalSnapshot> Portals = new List<PortalSnapshot>();

            public SceneSnapshot(string sceneName, string path) {
                SceneName = sceneName;
                Path = path;
            }

            public PortalSnapshot FindPortal(string targetSceneName, string targetSpawnId) {
                foreach (var portal in Portals) {
                    if (portal.TargetSceneName == targetSceneName && portal.TargetSpawnId == targetSpawnId) {
                        return portal;
                    }
                }
                return null;
            }

            public PortalSnapshot FindReversePortal(string sourceSceneName) {
                foreach (var portal in Portals) {
                    if (portal.TargetSceneName == sourceSceneName) {
                        return portal;
                    }
                }
                return null;
            }
        }

        class PortalSnapshot {
            public readonly string Name;
            public readonly string TargetSceneName;
            public readonly string TargetSpawnId;
            public readonly Vector3 Position;
            public readonly float ConfirmDistance;
            public readonly bool IsDungeonEntrance;

            public PortalSnapshot(string name, string targetSceneName, string targetSpawnId, Vector3 position, float confirmDistance, bool isDungeonEntrance) {
                Name = name;
                TargetSceneName = targetSceneName;
                TargetSpawnId = targetSpawnId;
                Position = position;
                ConfirmDistance = confirmDistance;
                IsDungeonEntrance = isDungeonEntrance;
            }
        }

        class RouteStep {
            public readonly string Label;
            public readonly string FromSceneName;
            public readonly string ToSceneName;
            public readonly string TargetSpawnId;

            public RouteStep(string label, string fromSceneName, string toSceneName, string targetSpawnId) {
                Label = label;
                FromSceneName = fromSceneName;
                ToSceneName = toSceneName;
                TargetSpawnId = targetSpawnId;
            }
        }
    }
}
