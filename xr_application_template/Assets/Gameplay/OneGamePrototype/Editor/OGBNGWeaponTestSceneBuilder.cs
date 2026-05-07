using System;
using System.IO;
using System.Text;
using BNG;
using OneGamePrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype.EditorTools {

    public static class OGBNGWeaponTestSceneBuilder {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string DataPath = RootPath + "/Data";
        const string MaterialsPath = RootPath + "/Materials";
        const string ScenesPath = RootPath + "/Scenes";
        const string SceneName = "OG_BNGWeaponQuickTest";
        const string ScenePath = ScenesPath + "/" + SceneName + ".unity";
        const string ReportPath = DataPath + "/OG_BNGWeaponQuickTestReport.md";
        const string XRRigPrefabPath = "Assets/BNG Framework/Prefabs/Player/XR Rig Advanced.prefab";
        const string EventSystemPrefabPath = "Assets/BNG Framework/Prefabs/EventSystem.prefab";

        static readonly WeaponSpec[] Weapons = {
            new WeaponSpec("bng_pistol", "BNG Pistol", "Assets/BNG Framework/Prefabs/Weapons/Pistol.prefab", 22f, new Vector3(-2.8f, 1.05f, 0.6f), new Vector3(0f, 90f, 0f)),
            new WeaponSpec("bng_rifle", "BNG Rifle", "Assets/BNG Framework/Prefabs/Weapons/Rifle.prefab", 32f, new Vector3(-0.6f, 1.1f, 0.6f), new Vector3(0f, 90f, 0f)),
            new WeaponSpec("bng_shotgun", "BNG Shotgun", "Assets/BNG Framework/Prefabs/Weapons/Shotgun.prefab", 45f, new Vector3(1.8f, 1.1f, 0.6f), new Vector3(0f, 90f, 0f)),
            new WeaponSpec("bng_katana", "BNG Katana", "Assets/BNG Framework/Prefabs/Weapons/Katana.prefab", 35f, new Vector3(3.8f, 1.15f, 0.6f), new Vector3(0f, 0f, 85f)),
            new WeaponSpec("bng_knife", "BNG Knife", "Assets/BNG Framework/Prefabs/Weapons/Knife.prefab", 18f, new Vector3(5.2f, 1.05f, 0.6f), new Vector3(0f, 0f, 80f))
        };

        [MenuItem("OneGame/Prototype/Generate BNG Weapon Quick Test")]
        public static void GenerateBNGWeaponQuickTestMenu() {
            GenerateBNGWeaponQuickTest();
        }

        public static void GenerateBNGWeaponQuickTestBatch() {
            GenerateBNGWeaponQuickTest();
        }

        [MenuItem("OneGame/Prototype/Validate BNG Weapon Quick Test")]
        public static void ValidateBNGWeaponQuickTestMenu() {
            var result = ValidateScene();
            if (result.Errors > 0) {
                Debug.LogError("OneGame BNG weapon quick test validation failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame BNG weapon quick test validation passed. See " + ReportPath);
            }
        }

        public static void ValidateBNGWeaponQuickTestBatch() {
            var result = ValidateScene();
            if (result.Errors > 0) {
                throw new Exception("OneGame BNG weapon quick test validation failed with " + result.Errors + " errors. See " + ReportPath);
            }
        }

        static void GenerateBNGWeaponQuickTest() {
            EnsureFolders();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("OG_BNGWeaponQuickTest_Root");
            root.AddComponent<OGGeneratedSceneRoot>();

            CreateRuntime();
            InstantiatePrefab(XRRigPrefabPath, "XR Rig Advanced", new Vector3(0f, 1f, -4.5f), Quaternion.identity, null);
            var slotInstaller = UnityEngine.Object.FindObjectOfType<OGPlayerBodySlotInstaller>(true);
            if (slotInstaller != null) {
                slotInstaller.EnsureEditorPreviewSlots();
            }

            InstantiatePrefab(EventSystemPrefabPath, "EventSystem", Vector3.zero, Quaternion.identity, null);
            CreateLighting();
            CreateArena(root.transform);
            CreateWeaponRack(root.transform);
            CreateWeapons(root.transform);
            CreateTargets(root.transform);
            CreateLabel(root.transform, "BNG 现成武器快速接入测试", new Vector3(0f, 3.2f, 11.6f), 0.22f, Color.white);
            CreateLabel(root.transform, "拿起桌上武器，射击或挥砍前方靶子", new Vector3(0f, 2.75f, 11.6f), 0.14f, new Color(0.85f, 0.95f, 1f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            WriteReport("generated", 0, 0, Weapons.Length, 4);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame BNG weapon quick test scene generated: " + ScenePath);
        }

        static ValidationResult ValidateScene() {
            EnsureFolders();
            var result = new ValidationResult();
            if (!File.Exists(ScenePath)) {
                result.AddError("Scene file missing: `" + ScenePath + "`.");
                WriteReport("validation failed", result.Errors, result.Warnings, 0, 0, result.Report.ToString());
                return result;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            if (UnityEngine.Object.FindObjectOfType<OGGameState>(true) == null) {
                result.AddError("Scene is missing `OGGameState`.");
            }

            if (UnityEngine.Object.FindObjectOfType<BNGPlayerController>(true) == null) {
                result.AddError("Scene is missing BNG `BNGPlayerController`.");
            }

            var adapters = UnityEngine.Object.FindObjectsOfType<OGBNGWeaponAdapter>(true);
            if (adapters.Length < Weapons.Length) {
                result.AddError("Expected at least " + Weapons.Length + " `OGBNGWeaponAdapter` components, found " + adapters.Length + ".");
            }

            foreach (var adapter in adapters) {
                adapter.ApplyConfiguration();
                bool hasRaycast = adapter.GetComponentsInChildren<RaycastWeapon>(true).Length > 0;
                bool hasMelee = adapter.GetComponent<OGWeapon>() != null;
                if (!hasRaycast && !hasMelee) {
                    result.AddError("Weapon `" + adapter.name + "` has neither BNG raycast weapon nor OneGame melee fallback.");
                }
            }

            var raycastWeapons = UnityEngine.Object.FindObjectsOfType<RaycastWeapon>(true);
            if (raycastWeapons.Length < 3) {
                result.AddError("Expected at least 3 BNG raycast weapons, found " + raycastWeapons.Length + ".");
            }

            foreach (var weapon in raycastWeapons) {
                if (weapon.Damage <= 0f) {
                    result.AddError("Raycast weapon `" + weapon.name + "` has non-positive damage.");
                }

                if (weapon.ReloadMethod != ReloadType.InfiniteAmmo) {
                    result.AddWarning("Raycast weapon `" + weapon.name + "` is not configured for infinite ammo.");
                }
            }

            var bridges = UnityEngine.Object.FindObjectsOfType<OGBNGDamageBridge>(true);
            if (bridges.Length < 4) {
                result.AddError("Expected at least 4 `OGBNGDamageBridge` target colliders, found " + bridges.Length + ".");
            }

            foreach (var bridge in bridges) {
                if (bridge.targetHealth == null) {
                    result.AddError("Damage bridge `" + bridge.name + "` has no `targetHealth`.");
                }
            }

            WriteReport(result.Errors > 0 ? "validation failed" : "validation passed", result.Errors, result.Warnings, adapters.Length, bridges.Length, result.Report.ToString());
            if (result.Errors == 0) {
                Debug.Log("OneGame BNG weapon quick test validation passed. See " + ReportPath);
            }

            return result;
        }

        static void CreateRuntime() {
            var runtime = new GameObject("OG_Runtime");
            runtime.AddComponent<OGGameState>();
            runtime.AddComponent<OGPlayerVitals>();
            runtime.AddComponent<OGKeyboardVRInputMapper>();
            runtime.AddComponent<OGPrototypeHUD>();
            runtime.AddComponent<OGPlayerBodySlotInstaller>();
        }

        static void CreateLighting() {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.34f, 0.38f);
        }

        static void CreateArena(Transform root) {
            CreateCube(root, "OG_BNGTest_Ground", new Vector3(0f, -0.05f, 4f), new Vector3(14f, 0.1f, 18f), Material("OG_BNGTest_Ground", new Color(0.18f, 0.23f, 0.2f)));
            CreateCube(root, "OG_BNGTest_Backstop", new Vector3(0f, 1.5f, 12.2f), new Vector3(12f, 3f, 0.3f), Material("OG_BNGTest_Backstop", new Color(0.22f, 0.2f, 0.24f)));
            CreateCube(root, "OG_BNGTest_LeftWall", new Vector3(-7f, 1.2f, 4f), new Vector3(0.2f, 2.4f, 16f), Material("OG_BNGTest_Wall", new Color(0.16f, 0.18f, 0.22f)));
            CreateCube(root, "OG_BNGTest_RightWall", new Vector3(7f, 1.2f, 4f), new Vector3(0.2f, 2.4f, 16f), Material("OG_BNGTest_Wall", new Color(0.16f, 0.18f, 0.22f)));
        }

        static void CreateWeaponRack(Transform root) {
            var mat = Material("OG_BNGTest_Rack", new Color(0.33f, 0.26f, 0.18f));
            CreateCube(root, "OG_BNGTest_WeaponTable", new Vector3(1.2f, 0.65f, 0.6f), new Vector3(9.2f, 0.18f, 1.3f), mat);
            CreateCube(root, "OG_BNGTest_WeaponTable_LegA", new Vector3(-3.1f, 0.3f, 0.05f), new Vector3(0.18f, 0.6f, 0.18f), mat);
            CreateCube(root, "OG_BNGTest_WeaponTable_LegB", new Vector3(5.5f, 0.3f, 0.05f), new Vector3(0.18f, 0.6f, 0.18f), mat);
            CreateCube(root, "OG_BNGTest_WeaponTable_LegC", new Vector3(-3.1f, 0.3f, 1.15f), new Vector3(0.18f, 0.6f, 0.18f), mat);
            CreateCube(root, "OG_BNGTest_WeaponTable_LegD", new Vector3(5.5f, 0.3f, 1.15f), new Vector3(0.18f, 0.6f, 0.18f), mat);
        }

        static void CreateWeapons(Transform root) {
            foreach (var spec in Weapons) {
                var weapon = InstantiatePrefab(spec.PrefabPath, spec.DisplayName, spec.Position, Quaternion.Euler(spec.Euler), root);
                if (weapon == null) {
                    weapon = CreateMissingWeaponMarker(root, spec);
                }

                var adapter = weapon.GetComponent<OGBNGWeaponAdapter>();
                if (adapter == null) {
                    adapter = weapon.AddComponent<OGBNGWeaponAdapter>();
                }

                adapter.weaponId = spec.Id;
                adapter.damage = spec.Damage;
                adapter.forceInfiniteAmmo = true;
                adapter.forceRaycastMode = true;
                adapter.enableMeleeFallback = true;
                adapter.ApplyConfiguration();
                CreateLabel(root, spec.DisplayName, spec.Position + new Vector3(0f, 0.45f, -0.45f), 0.09f, Color.white);
            }
        }

        static void CreateTargets(Transform root) {
            CreateTarget(root, "OG_Target_Close", "近战靶", new Vector3(-2.6f, 0.9f, 4.2f), 80f, new Color(0.9f, 0.42f, 0.25f));
            CreateTarget(root, "OG_Target_Mid_A", "射击靶 A", new Vector3(0f, 0.9f, 7f), 100f, new Color(0.8f, 0.35f, 0.35f));
            CreateTarget(root, "OG_Target_Mid_B", "射击靶 B", new Vector3(2.7f, 0.9f, 8.5f), 100f, new Color(0.35f, 0.65f, 0.9f));
            CreateTarget(root, "OG_Target_Far", "远距靶", new Vector3(0f, 0.9f, 10.8f), 120f, new Color(0.8f, 0.75f, 0.28f));
        }

        static void CreateTarget(Transform root, string name, string label, Vector3 position, float healthValue, Color color) {
            var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            target.name = name;
            target.transform.SetParent(root);
            target.transform.position = position;
            target.transform.localScale = new Vector3(0.65f, 1.15f, 0.65f);
            AssignMaterial(target, Material(name + "_Mat", color));

            var health = target.AddComponent<OGHealth>();
            health.maxHealth = healthValue;
            health.currentHealth = healthValue;
            health.destroyOnDeath = false;

            var bridge = target.AddComponent<OGBNGDamageBridge>();
            bridge.targetHealth = health;
            bridge.Health = healthValue;
            bridge.DestroyOnDeath = false;
            bridge.logHits = true;

            CreateLabel(root, label + " / HP " + Mathf.RoundToInt(healthValue), position + new Vector3(0f, 1.65f, 0f), 0.1f, Color.white);
        }

        static GameObject InstantiatePrefab(string path, string fallbackName, Vector3 position, Quaternion rotation, Transform parent) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) {
                Debug.LogWarning("Missing prefab: " + path);
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) {
                return null;
            }

            instance.name = fallbackName;
            instance.transform.SetParent(parent);
            instance.transform.position = position;
            instance.transform.rotation = rotation;
            return instance;
        }

        static GameObject CreateMissingWeaponMarker(Transform root, WeaponSpec spec) {
            var marker = CreateCube(root, spec.DisplayName + "_MissingMarker", spec.Position, Vector3.one * 0.35f, Material("OG_BNGTest_Missing", Color.magenta));
            CreateLabel(root, "缺少 Prefab: " + spec.DisplayName, spec.Position + Vector3.up * 0.6f, 0.08f, Color.magenta);
            return marker;
        }

        static GameObject CreateCube(Transform parent, string name, Vector3 position, Vector3 scale, Material material) {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent);
            cube.transform.position = position;
            cube.transform.localScale = scale;
            AssignMaterial(cube, material);
            return cube;
        }

        static void CreateLabel(Transform parent, string text, Vector3 position, float size, Color color) {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent);
            go.transform.position = position;

            var label = go.AddComponent<OGPrototypeLabel>();
            label.label = text;
            label.localOffset = Vector3.zero;
            label.fontAsset = OGTMPFontAssetUtility.GetOrCreateFontAsset();
            label.fontSize = Mathf.Clamp(size * 6f, 0.45f, 1.3f);
            label.EnsureText();

            var textMesh = go.GetComponentInChildren<TMPro.TextMeshPro>(true);
            if (textMesh != null) {
                textMesh.color = color;
            }
        }

        static Material Material(string name, Color color) {
            string path = MaterialsPath + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) {
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) {
                shader = Shader.Find("Standard");
            }

            material = new Material(shader);
            material.name = name;
            SetMaterialColor(material, color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void AssignMaterial(GameObject go, Material material) {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) {
                renderer.sharedMaterial = material;
            }
        }

        static void SetMaterialColor(Material material, Color color) {
            if (material.HasProperty("_BaseColor")) {
                material.SetColor("_BaseColor", color);
            }
            else if (material.HasProperty("_Color")) {
                material.SetColor("_Color", color);
            }
        }

        static void EnsureFolders() {
            Directory.CreateDirectory(DataPath);
            Directory.CreateDirectory(MaterialsPath);
            Directory.CreateDirectory(ScenesPath);
        }

        static void WriteReport(string status, int errors, int warnings, int weaponCount, int bridgeCount, string detail = "") {
            var report = new StringBuilder();
            report.AppendLine("# OneGame BNG Weapon Quick Test Report");
            report.AppendLine();
            report.AppendLine("- Status: " + status);
            report.AppendLine("- Scene: `" + ScenePath + "`");
            report.AppendLine("- Weapons configured: " + weaponCount);
            report.AppendLine("- Damage bridges: " + bridgeCount);
            report.AppendLine("- Errors: " + errors);
            report.AppendLine("- Warnings: " + warnings);
            report.AppendLine();
            report.AppendLine("## Mounted BNG Prefabs");
            report.AppendLine();
            foreach (var weapon in Weapons) {
                report.AppendLine("- `" + weapon.PrefabPath + "` -> `" + weapon.DisplayName + "`");
            }

            if (!string.IsNullOrEmpty(detail)) {
                report.AppendLine();
                report.AppendLine("## Validation Detail");
                report.AppendLine();
                report.Append(detail);
            }

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();
        }

        struct WeaponSpec {
            public readonly string Id;
            public readonly string DisplayName;
            public readonly string PrefabPath;
            public readonly float Damage;
            public readonly Vector3 Position;
            public readonly Vector3 Euler;

            public WeaponSpec(string id, string displayName, string prefabPath, float damage, Vector3 position, Vector3 euler) {
                Id = id;
                DisplayName = displayName;
                PrefabPath = prefabPath;
                Damage = damage;
                Position = position;
                Euler = euler;
            }
        }

        class ValidationResult {
            public int Errors;
            public int Warnings;
            public readonly StringBuilder Report = new StringBuilder();

            public void AddError(string message) {
                Errors++;
                Report.AppendLine("- ERROR: " + message);
            }

            public void AddWarning(string message) {
                Warnings++;
                Report.AppendLine("- WARNING: " + message);
            }
        }
    }
}
