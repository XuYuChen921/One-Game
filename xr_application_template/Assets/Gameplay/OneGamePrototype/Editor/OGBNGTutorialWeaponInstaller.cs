using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BNG;
using OneGamePrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public static class OGBNGTutorialWeaponInstaller {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string DataPath = RootPath + "/Data";
        const string MaterialsPath = RootPath + "/Materials";
        const string ScenePath = RootPath + "/Scenes/OG_00_TutorialTraining.unity";
        const string ReportPath = DataPath + "/OG_BNGTutorialWeaponsReport.md";
        const string RackName = "OG_Tutorial_BNGWeaponRack";

        static readonly BNGTutorialWeaponSpec[] Weapons = {
            new BNGTutorialWeaponSpec("bng_pistol", "BNG 手枪", "Assets/BNG Framework/Prefabs/Weapons/Pistol.prefab", 22f, RackSlot(0, 0, 1.05f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_pistol_220", "BNG 220手枪", "Assets/BNG Framework/Prefabs/Weapons/Pistol 220.prefab", 24f, RackSlot(1, 0, 1.05f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_pistol_auto", "BNG 自动手枪", "Assets/BNG Framework/Prefabs/Weapons/PistolAutomatic Variant.prefab", 26f, RackSlot(2, 0, 1.05f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_pistol_silenced", "BNG 消音手枪", "Assets/BNG Framework/Prefabs/Weapons/PistolSilenced.prefab", 24f, RackSlot(3, 0, 1.05f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_pistol_new", "BNG 新式手枪", "Assets/BNG Framework/Prefabs/Weapons/PistolNEW.prefab", 24f, RackSlot(4, 0, 1.05f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_revolver", "BNG 左轮", "Assets/BNG Framework/Prefabs/Weapons/FullBody/Revolver.prefab", 30f, RackSlot(5, 0, 1.05f), GunEuler()),

            new BNGTutorialWeaponSpec("bng_rifle", "BNG 步枪", "Assets/BNG Framework/Prefabs/Weapons/Rifle.prefab", 32f, RackSlot(0, 1, 1.1f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_rifle_grip", "BNG 握把步枪", "Assets/BNG Framework/Prefabs/Weapons/RifleWithGrip Variant.prefab", 34f, RackSlot(1, 1, 1.1f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_rifle_attachments", "BNG 配件步枪", "Assets/BNG Framework/Prefabs/Weapons/Rifle Attachments.prefab", 36f, RackSlot(2, 1, 1.1f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_marksman_rifle", "BNG 精确步枪", "Assets/BNG Framework/Prefabs/Weapons/FullBody/Rifle Marksman.prefab", 42f, RackSlot(3, 1, 1.1f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_shotgun", "BNG 霰弹枪", "Assets/BNG Framework/Prefabs/Weapons/Shotgun.prefab", 45f, RackSlot(4, 1, 1.1f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_shotgun_short", "BNG 短霰弹", "Assets/BNG Framework/Prefabs/Weapons/Shotgun Short.prefab", 42f, RackSlot(5, 1, 1.1f), GunEuler()),

            new BNGTutorialWeaponSpec("bng_sawed_off", "BNG 短管猎枪", "Assets/BNG Framework/Prefabs/Weapons/Sawed Off.prefab", 40f, RackSlot(0, 2, 1.1f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_launcher", "BNG 发射器", "Assets/BNG Framework/Prefabs/Weapons/Missile Launcher.prefab", 70f, RackSlot(1, 2, 1.12f), GunEuler()),
            new BNGTutorialWeaponSpec("bng_katana", "BNG 武士刀", "Assets/BNG Framework/Prefabs/Weapons/Katana.prefab", 35f, RackSlot(2, 2, 1.12f), BladeEuler()),
            new BNGTutorialWeaponSpec("bng_katana_2h", "BNG 双手刀", "Assets/BNG Framework/Prefabs/Weapons/Katana 2H.prefab", 42f, RackSlot(3, 2, 1.12f), BladeEuler()),
            new BNGTutorialWeaponSpec("bng_staff_2h", "BNG 双手法杖", "Assets/BNG Framework/Prefabs/Weapons/Staff 2H.prefab", 30f, RackSlot(4, 2, 1.12f), BladeEuler()),
            new BNGTutorialWeaponSpec("bng_knife", "BNG 短刀", "Assets/BNG Framework/Prefabs/Weapons/Knife.prefab", 18f, RackSlot(5, 2, 1.06f), BladeEuler())
        };

        static readonly BNGTutorialSupplySpec[] BngAmmoSupplies = {
            new BNGTutorialSupplySpec("bng_pistol_clip", "手枪弹匣", "Assets/BNG Framework/Prefabs/Weapons/PistolClip.prefab", AmmoSlot(0), GunEuler(), 1f),
            new BNGTutorialSupplySpec("bng_pistol_large_clip", "大容量手枪弹匣", "Assets/BNG Framework/Prefabs/Weapons/PistolClipLarge.prefab", AmmoSlot(1), GunEuler(), 1f),
            new BNGTutorialSupplySpec("bng_rifle_clip", "步枪弹匣", "Assets/BNG Framework/Prefabs/Weapons/RifleClip.prefab", AmmoSlot(2), GunEuler(), 1f),
            new BNGTutorialSupplySpec("bng_rifle_drum", "步枪弹鼓", "Assets/BNG Framework/Prefabs/Weapons/RifleClipDrum.prefab", AmmoSlot(3), GunEuler(), 1f),
            new BNGTutorialSupplySpec("bng_revolver_round", "左轮子弹", "Assets/BNG Framework/Prefabs/Weapons/RevolverBullet.prefab", AmmoSlot(4), GunEuler(), 1.2f),
            new BNGTutorialSupplySpec("bng_shotgun_shell", "霰弹", "Assets/BNG Framework/Prefabs/Weapons/Shell.prefab", AmmoSlot(5), GunEuler(), 1.2f),
            new BNGTutorialSupplySpec("bng_small_shell", "短霰弹", "Assets/BNG Framework/Prefabs/Weapons/ShellSmall.prefab", AmmoSlot(6), GunEuler(), 1.2f),
            new BNGTutorialSupplySpec("bng_missile", "发射器弹药", "Assets/BNG Framework/Prefabs/Weapons/Missile.prefab", AmmoSlot(7), GunEuler(), 1f)
        };

        static readonly BNGTutorialPickupSpec[] InventorySupplies = {
            new BNGTutorialPickupSpec("bullet_basic", "基础子弹包 x60", 60, 99, SupplyPackSlot(0), new Color(0.45f, 0.45f, 0.45f)),
            new BNGTutorialPickupSpec("arrow_basic", "基础箭矢包 x30", 30, 99, SupplyPackSlot(1), new Color(0.5f, 0.31f, 0.14f)),
            new BNGTutorialPickupSpec("bandage_basic", "粗制绷带包 x6", 6, 20, SupplyPackSlot(2), new Color(0.9f, 0.86f, 0.72f)),
            new BNGTutorialPickupSpec("water_flask", "水壶 x3", 3, 10, SupplyPackSlot(3), new Color(0.22f, 0.58f, 0.9f)),
            new BNGTutorialPickupSpec("torch_basic", "火把 x4", 4, 20, SupplyPackSlot(4), new Color(1f, 0.44f, 0.1f)),
            new BNGTutorialPickupSpec("seed_turnip", "萝卜种子 x12", 12, 30, SupplyPackSlot(5), new Color(0.34f, 0.72f, 0.32f))
        };

        static readonly BNGTutorialToolSpec[] LifeTools = {
            new BNGTutorialToolSpec("axe", "生活斧", ToolSlot(0), new Color(0.46f, 0.29f, 0.14f), BNGTutorialToolShape.Axe, 8f),
            new BNGTutorialToolSpec("hammer", "BNG 修理锤", "Assets/BNG Framework/Prefabs/Hammer.prefab", ToolSlot(1), new Color(0.42f, 0.42f, 0.42f), BNGTutorialToolShape.Hammer, 7f),
            new BNGTutorialToolSpec("pickaxe", "采矿镐", ToolSlot(2), new Color(0.34f, 0.34f, 0.38f), BNGTutorialToolShape.Pickaxe, 7f),
            new BNGTutorialToolSpec("hoe", "农用锄", ToolSlot(3), new Color(0.48f, 0.34f, 0.16f), BNGTutorialToolShape.Hoe, 4f),
            new BNGTutorialToolSpec("sickle", "采集镰刀", ToolSlot(4), new Color(0.5f, 0.52f, 0.55f), BNGTutorialToolShape.Sickle, 5f),
            new BNGTutorialToolSpec("fishing_rod", "简易鱼竿", ToolSlot(5), new Color(0.52f, 0.32f, 0.15f), BNGTutorialToolShape.FishingRod, 2f),
            new BNGTutorialToolSpec("torch_basic", "手持火把", ToolSlot(6), new Color(1f, 0.44f, 0.1f), BNGTutorialToolShape.Torch, 2f)
        };

        [MenuItem("OneGame/Prototype/Install BNG Weapons Into Tutorial")]
        public static void InstallBNGWeaponsIntoTutorialMenu() {
            InstallBNGWeaponsIntoTutorialBatch();
        }

        public static void InstallBNGWeaponsIntoTutorialBatch() {
            EnsureFolders();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = FindOrCreateSceneRoot();
            InstallIntoOpenTutorialScene(root);
            EnsureSceneDamageBridges(root);
            EditorSceneManager.SaveScene(scene);
            WriteReport("installed", 0, 0);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame BNG tutorial weapons installed. See " + ReportPath);
        }

        [MenuItem("OneGame/Prototype/Validate BNG Tutorial Weapons")]
        public static void ValidateBNGTutorialWeaponsMenu() {
            var result = ValidateBNGTutorialWeapons();
            if (result.Errors > 0) {
                Debug.LogError("OneGame BNG tutorial weapon validation failed. See " + ReportPath);
            }
            else {
                Debug.Log("OneGame BNG tutorial weapon validation passed. See " + ReportPath);
            }
        }

        public static void ValidateBNGTutorialWeaponsBatch() {
            var result = ValidateBNGTutorialWeapons();
            if (result.Errors > 0) {
                throw new Exception("OneGame BNG tutorial weapon validation failed with " + result.Errors + " errors. See " + ReportPath);
            }
        }

        public static void InstallIntoOpenTutorialScene(Transform sceneRoot) {
            EnsureFolders();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();

            RemoveGeneratedGreyboxWeapons(sceneRoot);
            var existing = GameObject.Find(RackName);
            if (existing != null) {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            var rack = new GameObject(RackName);
            rack.transform.SetParent(sceneRoot, false);
            CreateRackGeometry(rack.transform);

            foreach (var spec in Weapons) {
                var weapon = InstantiateWeaponPrefab(spec, rack.transform);
                if (weapon == null) {
                    weapon = CreateMissingMarker(spec, rack.transform);
                }

                ConfigureWeaponInstance(weapon, spec);
                CreateLabel(rack.transform, spec.DisplayName, spec.Position + new Vector3(0f, 0.45f, -0.45f), 0.55f);
            }

            CreateLabel(rack.transform, "短枪桌", new Vector3(-3.8f, 1.42f, -0.35f), 0.52f);
            CreateLabel(rack.transform, "长枪桌", new Vector3(2.2f, 1.42f, -0.35f), 0.52f);
            CreateLabel(rack.transform, "重武器 / 近战桌", new Vector3(-3.8f, 1.42f, 2.42f), 0.52f);

            InstallAmmoSupplies(rack.transform);
            InstallLifeTools(rack.transform);

            CreateLabel(rack.transform, "BNG 武器 / 弹药 / 生活工具分桌", new Vector3(-0.7f, 1.72f, -0.9f), 0.72f);
            EnsureSceneDamageBridges(sceneRoot);
            RemoveGeneratedMissingMeshFilters(rack);
        }

        static void InstallAmmoSupplies(Transform parent) {
            foreach (var spec in BngAmmoSupplies) {
                var supply = InstantiateSupplyPrefab(spec, parent);
                if (supply == null) {
                    supply = CreateSupplyMissingMarker(spec, parent);
                }

                ConfigureSupplyInstance(supply, spec);
                CreateLabel(parent, spec.DisplayName, spec.Position + new Vector3(0f, 0.32f, -0.25f), 0.42f);
            }

            foreach (var spec in InventorySupplies) {
                var pack = CreateInventorySupplyPack(parent, spec);
                CreateLabel(parent, spec.DisplayName, pack.transform.position + new Vector3(0f, 0.35f, -0.25f), 0.42f);
            }

            CreateLabel(parent, "弹药补给", new Vector3(2.2f, 1.42f, 2.42f), 0.58f);
            CreateLabel(parent, "消耗补给", new Vector3(-3.8f, 1.42f, 5.12f), 0.58f);
        }

        static void InstallLifeTools(Transform parent) {
            foreach (var spec in LifeTools) {
                var tool = CreateLifeTool(parent, spec);
                ConfigureToolInstance(tool, spec);
                CreateLabel(parent, spec.DisplayName, spec.Position + new Vector3(0f, 0.42f, -0.25f), 0.42f);
            }

            CreateLabel(parent, "基础生活工具", new Vector3(2.2f, 1.42f, 5.12f), 0.58f);
        }

        static void RemoveGeneratedGreyboxWeapons(Transform sceneRoot) {
            if (sceneRoot == null) {
                return;
            }

            for (int i = sceneRoot.childCount - 1; i >= 0; i--) {
                var child = sceneRoot.GetChild(i);
                if (child != null && child.name.StartsWith("OG_Tutorial_Weapon_", StringComparison.Ordinal)) {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            var descendants = sceneRoot.GetComponentsInChildren<Transform>(true);
            for (int i = descendants.Length - 1; i >= 0; i--) {
                var child = descendants[i];
                if (child == null || child == sceneRoot) {
                    continue;
                }

                if (child.name.StartsWith("OG_Label_OG_Tutorial_Weapon_", StringComparison.Ordinal) ||
                    child.name.StartsWith("Label_OG_Tutorial_Weapon_", StringComparison.Ordinal) ||
                    child.name.StartsWith("OG_Label_Label_BNG ", StringComparison.Ordinal) ||
                    child.name.StartsWith("Label_BNG ", StringComparison.Ordinal)) {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        static ValidationResult ValidateBNGTutorialWeapons() {
            EnsureFolders();
            var result = new ValidationResult();
            if (!File.Exists(ScenePath)) {
                result.AddError("Scene file missing: `" + ScenePath + "`.");
                WriteReport("validation failed", result.Errors, result.Warnings, result.Report.ToString());
                return result;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var rack = GameObject.Find(RackName);
            if (rack == null) {
                result.AddError("Tutorial scene is missing `" + RackName + "`.");
            }

            var adapters = rack != null ? rack.GetComponentsInChildren<OGBNGWeaponAdapter>(true) : new OGBNGWeaponAdapter[0];
            if (adapters.Length < Weapons.Length) {
                result.AddError("Expected at least " + Weapons.Length + " BNG weapon adapters, found " + adapters.Length + ".");
            }

            foreach (var adapter in adapters) {
                if (adapter == null) {
                    continue;
                }

                adapter.ApplyConfiguration();
                var grabbables = adapter.GetComponentsInChildren<Grabbable>(true);
                Grabbable primary = null;
                foreach (var grab in grabbables) {
                    if (grab == null || grab.GetComponent<SnapZone>() != null) {
                        continue;
                    }

                    if (primary == null || grab.transform == adapter.transform) {
                        primary = grab;
                    }

                    if (!grab.CanBeSnappedToSnapZone) {
                        result.AddError("BNG weapon `" + adapter.name + "` has a grabbable that cannot be snapped to body slots: `" + grab.name + "`.");
                    }
                }

                if (primary == null) {
                    result.AddError("BNG weapon `" + adapter.name + "` is missing a usable `Grabbable`.");
                }
                else {
                    if (primary.GrabMechanic != GrabType.Snap) {
                        result.AddError("BNG weapon `" + adapter.name + "` primary grabbable should use snap/adaptive grip.");
                    }

                    if (primary.GrabPoints == null || primary.GrabPoints.Count == 0) {
                        result.AddError("BNG weapon `" + adapter.name + "` primary grabbable has no grip points.");
                    }
                }

                bool hasRaycast = adapter.GetComponentsInChildren<RaycastWeapon>(true).Length > 0;
                bool hasMelee = adapter.GetComponent<OGWeapon>() != null;
                if (!hasRaycast && !hasMelee) {
                    result.AddError("BNG weapon `" + adapter.name + "` has no raycast weapon and no melee fallback.");
                }
            }

            ValidateAmmoSupplies(rack != null ? rack.transform : null, result);
            ValidateLifeTools(rack != null ? rack.transform : null, result);
            ValidateDisplayTables(rack != null ? rack.transform : null, result);

            int bridgeCount = 0;
            foreach (var health in UnityEngine.Object.FindObjectsOfType<OGHealth>(true)) {
                if (health == null || !health.name.Contains("Enemy")) {
                    continue;
                }

                if (health.GetComponentsInChildren<OGBNGDamageBridge>(true).Length > 0) {
                    bridgeCount++;
                }
            }

            if (bridgeCount < 1) {
                result.AddError("No tutorial enemies have `OGBNGDamageBridge`.");
            }

            WriteReport(result.Errors > 0 ? "validation failed" : "validation passed", result.Errors, result.Warnings, result.Report.ToString());
            return result;
        }

        static void ValidateAmmoSupplies(Transform rack, ValidationResult result) {
            if (rack == null) {
                return;
            }

            foreach (var spec in BngAmmoSupplies) {
                var supply = FindRackChild(rack, SupplyObjectName(spec.Id));
                if (supply == null) {
                    result.AddError("Missing BNG ammo supply `" + spec.DisplayName + "`.");
                    continue;
                }

                var grab = supply.GetComponentInChildren<Grabbable>(true);
                if (grab == null) {
                    result.AddError("BNG ammo supply `" + spec.DisplayName + "` is missing `Grabbable`.");
                }
                else if (!grab.CanBeSnappedToSnapZone) {
                    result.AddError("BNG ammo supply `" + spec.DisplayName + "` cannot be snapped to body slots.");
                }
            }

            foreach (var spec in InventorySupplies) {
                var pack = FindRackChild(rack, InventoryPackObjectName(spec.ItemId));
                if (pack == null) {
                    result.AddError("Missing inventory supply pack `" + spec.DisplayName + "`.");
                    continue;
                }

                var pickup = pack.GetComponent<OGPickupItem>();
                if (pickup == null) {
                    result.AddError("Inventory supply pack `" + spec.DisplayName + "` is missing `OGPickupItem`.");
                }
                else if (pickup.itemId != spec.ItemId || pickup.count != spec.Count) {
                    result.AddError("Inventory supply pack `" + spec.DisplayName + "` has wrong item payload.");
                }

                var grab = pack.GetComponent<Grabbable>();
                if (grab == null || !grab.CanBeSnappedToSnapZone) {
                    result.AddError("Inventory supply pack `" + spec.DisplayName + "` should be grabbable and body-snappable.");
                }
            }
        }

        static void ValidateLifeTools(Transform rack, ValidationResult result) {
            if (rack == null) {
                return;
            }

            foreach (var spec in LifeTools) {
                var tool = FindRackChild(rack, ToolObjectName(spec.Id));
                if (tool == null) {
                    result.AddError("Missing life tool `" + spec.DisplayName + "`.");
                    continue;
                }

                var weapon = tool.GetComponent<OGWeapon>();
                if (weapon == null || weapon.weaponId != spec.Id) {
                    result.AddError("Life tool `" + spec.DisplayName + "` is missing `OGWeapon` with correct tool id.");
                }

                var grab = tool.GetComponent<Grabbable>();
                if (grab == null || !grab.CanBeSnappedToSnapZone) {
                    result.AddError("Life tool `" + spec.DisplayName + "` should be grabbable and body-snappable.");
                }
                else {
                    if (grab.GrabMechanic != GrabType.Snap) {
                        result.AddError("Life tool `" + spec.DisplayName + "` should use BNG snap grip.");
                    }

                    if (!HasUsableGrabPoint(grab)) {
                        result.AddError("Life tool `" + spec.DisplayName + "` has no configured BNG GrabPoint.");
                    }
                }

                if (tool.GetComponentsInChildren<OGWeaponHitbox>(true).Length == 0) {
                    result.AddError("Life tool `" + spec.DisplayName + "` has no tool hitboxes.");
                }
            }
        }

        static void ValidateDisplayTables(Transform rack, ValidationResult result) {
            if (rack == null) {
                return;
            }

            int tableCount = 0;
            foreach (var child in rack.GetComponentsInChildren<Transform>(true)) {
                if (child == null || !child.name.StartsWith("OG_Table_", StringComparison.Ordinal)) {
                    continue;
                }

                tableCount++;
                var top = child.Find("Top");
                if (top == null) {
                    result.AddError("Display table `" + child.name + "` is missing tabletop.");
                    continue;
                }

                Vector3 scale = top.localScale;
                if (scale.x > 5.6f || scale.z > 2.2f) {
                    result.AddError("Display table `" + child.name + "` is too large: " + scale.x.ToString("0.00") + "m x " + scale.z.ToString("0.00") + "m.");
                }
            }

            if (tableCount < 6) {
                result.AddError("Tutorial rack should be split into at least 6 small display tables, found " + tableCount + ".");
            }
        }

        static Transform FindRackChild(Transform rack, string objectName) {
            if (rack == null || string.IsNullOrEmpty(objectName)) {
                return null;
            }

            foreach (var child in rack.GetComponentsInChildren<Transform>(true)) {
                if (child != null && child.name == objectName) {
                    return child;
                }
            }

            return null;
        }

        static Transform FindOrCreateSceneRoot() {
            var generatedRoot = UnityEngine.Object.FindObjectOfType<OGGeneratedSceneRoot>(true);
            if (generatedRoot != null) {
                return generatedRoot.transform;
            }

            var root = GameObject.Find("OG_SceneRoot");
            if (root == null) {
                root = new GameObject("OG_SceneRoot");
                root.AddComponent<OGGeneratedSceneRoot>();
            }

            return root.transform;
        }

        static void CreateRackGeometry(Transform parent) {
            var rackMaterial = Material("OG_BNGTutorial_Rack", new Color(0.33f, 0.26f, 0.18f));
            CreateDisplayTable(parent, "Handguns", new Vector3(-3.8f, 0.72f, 0.7f), new Vector3(4.8f, 0.18f, 2.0f), rackMaterial);
            CreateDisplayTable(parent, "LongGuns", new Vector3(2.2f, 0.72f, 0.7f), new Vector3(5.2f, 0.18f, 2.0f), rackMaterial);
            CreateDisplayTable(parent, "HeavyMelee", new Vector3(-3.8f, 0.72f, 3.4f), new Vector3(4.8f, 0.18f, 1.9f), rackMaterial);
            CreateDisplayTable(parent, "Ammo", new Vector3(2.2f, 0.72f, 3.4f), new Vector3(5.2f, 0.18f, 1.9f), rackMaterial);
            CreateDisplayTable(parent, "Supplies", new Vector3(-3.8f, 0.72f, 6.1f), new Vector3(4.8f, 0.18f, 1.9f), rackMaterial);
            CreateDisplayTable(parent, "Tools", new Vector3(2.2f, 0.72f, 6.1f), new Vector3(5.4f, 0.18f, 1.9f), rackMaterial);
        }

        static void CreateDisplayTable(Transform parent, string id, Vector3 center, Vector3 topScale, Material material) {
            var root = new GameObject("OG_Table_" + id);
            root.transform.SetParent(parent, false);

            CreateCube(root.transform, "Top", center, topScale, material);
            CreateCube(root.transform, "BackRail", center + new Vector3(0f, 0.43f, topScale.z * 0.5f - 0.08f), new Vector3(topScale.x, 0.1f, 0.1f), material);
            CreateCube(root.transform, "FrontLip", center + new Vector3(0f, 0.16f, -topScale.z * 0.5f + 0.06f), new Vector3(topScale.x, 0.07f, 0.07f), material);

            float legX = topScale.x * 0.5f - 0.18f;
            float legZ = topScale.z * 0.5f - 0.18f;
            CreateCube(root.transform, "Leg_FL", new Vector3(center.x - legX, 0.35f, center.z - legZ), new Vector3(0.14f, 0.7f, 0.14f), material);
            CreateCube(root.transform, "Leg_FR", new Vector3(center.x + legX, 0.35f, center.z - legZ), new Vector3(0.14f, 0.7f, 0.14f), material);
            CreateCube(root.transform, "Leg_BL", new Vector3(center.x - legX, 0.35f, center.z + legZ), new Vector3(0.14f, 0.7f, 0.14f), material);
            CreateCube(root.transform, "Leg_BR", new Vector3(center.x + legX, 0.35f, center.z + legZ), new Vector3(0.14f, 0.7f, 0.14f), material);
        }

        static GameObject InstantiateWeaponPrefab(BNGTutorialWeaponSpec spec, Transform parent) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
            if (prefab == null) {
                Debug.LogWarning("Missing BNG weapon prefab: " + spec.PrefabPath);
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) {
                return null;
            }

            instance.name = spec.DisplayName;
            instance.transform.SetParent(parent, true);
            instance.transform.position = spec.Position;
            instance.transform.rotation = Quaternion.Euler(spec.Euler);
            return instance;
        }

        static void ConfigureWeaponInstance(GameObject weapon, BNGTutorialWeaponSpec spec) {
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
        }

        static void RemoveGeneratedMissingMeshFilters(GameObject root) {
            if (root == null) {
                return;
            }

            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var filter in filters) {
                if (filter == null || filter.sharedMesh != null || !HasBrokenMeshReference(filter)) {
                    continue;
                }

                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null) {
                    UnityEngine.Object.DestroyImmediate(renderer);
                }

                UnityEngine.Object.DestroyImmediate(filter);
            }
        }

        static bool HasBrokenMeshReference(MeshFilter filter) {
            if (filter == null) {
                return false;
            }

            var serializedObject = new SerializedObject(filter);
            var mesh = serializedObject.FindProperty("m_Mesh");
            return mesh != null
                && mesh.propertyType == SerializedPropertyType.ObjectReference
                && mesh.objectReferenceValue == null
                && mesh.objectReferenceInstanceIDValue != 0;
        }

        static GameObject InstantiateSupplyPrefab(BNGTutorialSupplySpec spec, Transform parent) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
            if (prefab == null) {
                Debug.LogWarning("Missing BNG ammo prefab: " + spec.PrefabPath);
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) {
                return null;
            }

            instance.name = SupplyObjectName(spec.Id);
            instance.transform.SetParent(parent, true);
            instance.transform.position = spec.Position;
            instance.transform.rotation = Quaternion.Euler(spec.Euler);
            instance.transform.localScale = Vector3.one * Mathf.Max(0.1f, spec.Scale);
            return instance;
        }

        static void ConfigureSupplyInstance(GameObject supply, BNGTutorialSupplySpec spec) {
            if (supply == null) {
                return;
            }

            var grabbables = supply.GetComponentsInChildren<Grabbable>(true);
            if (grabbables.Length == 0) {
                ConfigureGenericGrabbable(supply, 0.18f, GrabType.Precise, null);
            }
            else {
                foreach (var grab in grabbables) {
                    if (grab == null || grab.GetComponent<SnapZone>() != null) {
                        continue;
                    }

                    grab.CanBeSnappedToSnapZone = true;
                    grab.RemoteGrabbable = true;
                    grab.RemoteGrabDistance = Mathf.Max(grab.RemoteGrabDistance, 2.5f);
                    grab.MakeChildCollidersGrabbable = true;
                    ConfigureGrabbableChildren(grab);
                }
            }
        }

        static GameObject CreateInventorySupplyPack(Transform parent, BNGTutorialPickupSpec spec) {
            var material = Material("OG_BNGTutorial_Supply_" + spec.ItemId, spec.Color);
            var pack = CreateCube(parent, InventoryPackObjectName(spec.ItemId), spec.Position, new Vector3(0.62f, 0.24f, 0.42f), material);

            var pickup = pack.AddComponent<OGPickupItem>();
            pickup.displayName = spec.DisplayName;
            pickup.prompt = "拿起或放入背包";
            pickup.itemId = spec.ItemId;
            pickup.itemName = spec.DisplayName;
            pickup.count = Mathf.Max(1, spec.Count);
            pickup.maxStack = Mathf.Max(1, spec.MaxStack);
            pickup.destroyOnPickup = true;
            pickup.makeGrabbable = true;

            ConfigureGenericGrabbable(pack, 0.22f, GrabType.Precise, null);
            return pack;
        }

        static GameObject CreateLifeTool(Transform parent, BNGTutorialToolSpec spec) {
            if (!string.IsNullOrEmpty(spec.PrefabPath)) {
                var prefabTool = InstantiateToolPrefab(spec, parent);
                if (prefabTool != null) {
                    return prefabTool;
                }
            }

            var root = new GameObject(ToolObjectName(spec.Id));
            root.transform.SetParent(parent, true);
            root.transform.position = spec.Position;
            root.transform.rotation = Quaternion.Euler(0f, 0f, -72f);

            var handleMaterial = Material("OG_Tool_Handle", new Color(0.45f, 0.28f, 0.13f));
            var metalMaterial = Material("OG_Tool_Metal_" + spec.Id, spec.Color);
            var utilityMaterial = Material("OG_Tool_Utility_" + spec.Id, spec.Color);

            switch (spec.Shape) {
                case BNGTutorialToolShape.Axe:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.08f, 0.72f, 0.08f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "AxeHead", new Vector3(0.16f, 0.38f, 0f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.36f, 0.18f, 0.08f), metalMaterial);
                    break;
                case BNGTutorialToolShape.Hammer:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.08f, 0.68f, 0.08f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "HammerHead", new Vector3(0f, 0.4f, 0f), Quaternion.identity, new Vector3(0.42f, 0.16f, 0.16f), metalMaterial);
                    break;
                case BNGTutorialToolShape.Pickaxe:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.08f, 0.76f, 0.08f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "PickHead", new Vector3(0f, 0.43f, 0f), Quaternion.identity, new Vector3(0.68f, 0.12f, 0.1f), metalMaterial);
                    break;
                case BNGTutorialToolShape.Hoe:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.07f, 0.8f, 0.07f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "HoeBlade", new Vector3(0.16f, 0.43f, 0f), Quaternion.Euler(0f, 0f, -28f), new Vector3(0.12f, 0.42f, 0.08f), metalMaterial);
                    break;
                case BNGTutorialToolShape.Sickle:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, -0.08f, 0f), Quaternion.identity, new Vector3(0.07f, 0.52f, 0.07f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "SickleBlade", new Vector3(0.18f, 0.28f, 0f), Quaternion.Euler(0f, 0f, 34f), new Vector3(0.42f, 0.1f, 0.07f), metalMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "SickleTip", new Vector3(0.34f, 0.16f, 0f), Quaternion.Euler(0f, 0f, -24f), new Vector3(0.22f, 0.08f, 0.07f), metalMaterial);
                    break;
                case BNGTutorialToolShape.FishingRod:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "Rod", new Vector3(0f, 0.1f, 0f), Quaternion.identity, new Vector3(0.045f, 1.05f, 0.045f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Cube, "LineStub", new Vector3(0.12f, 0.62f, 0f), Quaternion.Euler(0f, 0f, -18f), new Vector3(0.025f, 0.46f, 0.025f), utilityMaterial);
                    break;
                case BNGTutorialToolShape.Torch:
                    CreateToolPart(root.transform, PrimitiveType.Cylinder, "TorchHandle", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.09f, 0.68f, 0.09f), handleMaterial);
                    CreateToolPart(root.transform, PrimitiveType.Sphere, "TorchFlame", new Vector3(0f, 0.43f, 0f), Quaternion.identity, new Vector3(0.22f, 0.22f, 0.22f), utilityMaterial);
                    break;
            }

            return root;
        }

        static GameObject InstantiateToolPrefab(BNGTutorialToolSpec spec, Transform parent) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
            if (prefab == null) {
                Debug.LogWarning("Missing BNG tool prefab: " + spec.PrefabPath);
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) {
                return null;
            }

            instance.name = ToolObjectName(spec.Id);
            instance.transform.SetParent(parent, true);
            instance.transform.position = spec.Position;
            instance.transform.rotation = Quaternion.Euler(0f, 0f, -72f);
            return instance;
        }

        static void ConfigureToolInstance(GameObject tool, BNGTutorialToolSpec spec) {
            if (tool == null) {
                return;
            }

            var existingGrab = tool.GetComponent<Grabbable>();
            Transform grip = null;
            if (!HasUsableGrabPoint(existingGrab)) {
                grip = new GameObject("OG_ToolGrip").transform;
                grip.SetParent(tool.transform, false);
                grip.localPosition = new Vector3(0f, -0.12f, 0f);
                grip.localRotation = Quaternion.identity;
            }

            ConfigureGenericGrabbable(tool, 0.65f, GrabType.Snap, grip);

            var weapon = tool.GetComponent<OGWeapon>();
            if (weapon == null) {
                weapon = tool.AddComponent<OGWeapon>();
            }

            weapon.weaponId = spec.Id;
            weapon.damage = Mathf.Max(1f, spec.Damage);
            weapon.minHitVelocity = 0.12f;
            weapon.manualAttackRadius = 0.55f;
            weapon.manualAttackDistance = 1.25f;
            weapon.pickupMessage = "已拿起工具：";

            foreach (var collider in tool.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.isTrigger) {
                    continue;
                }

                var hitbox = collider.GetComponent<OGWeaponHitbox>();
                if (hitbox == null) {
                    hitbox = collider.gameObject.AddComponent<OGWeaponHitbox>();
                }

                hitbox.owner = weapon;
            }
        }

        static GameObject CreateToolPart(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material) {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;

            var renderer = part.GetComponent<Renderer>();
            if (renderer != null) {
                renderer.sharedMaterial = material;
            }

            OGModelColliderUtility.NormalizePrimitiveSolidCollider(part, type);
            return part;
        }

        static void ConfigureGenericGrabbable(GameObject target, float mass, GrabType grabType, Transform grabPoint) {
            if (target == null) {
                return;
            }

            var body = target.GetComponent<Rigidbody>();
            if (body == null) {
                body = target.AddComponent<Rigidbody>();
            }

            body.mass = Mathf.Max(0.05f, mass);
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var grab = target.GetComponent<Grabbable>();
            if (grab == null) {
                grab = target.AddComponent<Grabbable>();
            }

            grab.GrabMechanic = grabType;
            grab.GrabPhysics = GrabPhysics.Velocity;
            grab.GrabButton = GrabButton.Grip;
            grab.Grabtype = HoldType.HoldDown;
            grab.RemoteGrabbable = true;
            grab.RemoteGrabDistance = Mathf.Max(grab.RemoteGrabDistance, 2.5f);
            grab.CanBeSnappedToSnapZone = true;
            grab.MakeChildCollidersGrabbable = true;
            grab.SnapHandModel = true;

            if (grabPoint != null) {
                var point = grabPoint.GetComponent<GrabPoint>();
                if (point == null) {
                    point = grabPoint.gameObject.AddComponent<GrabPoint>();
                }

                point.LeftHandIsValid = true;
                point.RightHandIsValid = true;
                point.InvertLeftHand = true;
                point.MaxDegreeDifferenceAllowed = 360f;
                point.handPoseType = HandPoseType.AutoPoseOnce;

                grab.GrabPoints = new List<Transform> { grabPoint };
            }
            else if (grabType == GrabType.Snap && !HasUsableGrabPoint(grab)) {
                var fallbackGrip = new GameObject("OG_ToolGrip").transform;
                fallbackGrip.SetParent(target.transform, false);
                fallbackGrip.localPosition = new Vector3(0f, -0.12f, 0f);
                fallbackGrip.localRotation = Quaternion.identity;

                var point = fallbackGrip.gameObject.AddComponent<GrabPoint>();
                point.LeftHandIsValid = true;
                point.RightHandIsValid = true;
                point.InvertLeftHand = true;
                point.MaxDegreeDifferenceAllowed = 360f;
                point.handPoseType = HandPoseType.AutoPoseOnce;

                grab.GrabPoints = new List<Transform> { fallbackGrip };
            }

            ConfigureGrabPoints(grab);

            ConfigureGrabbableChildren(grab);
        }

        static bool HasUsableGrabPoint(Grabbable grab) {
            if (grab == null || grab.GrabPoints == null) {
                return false;
            }

            foreach (var point in grab.GrabPoints) {
                if (point != null) {
                    return true;
                }
            }

            return false;
        }

        static void ConfigureGrabPoints(Grabbable grab) {
            if (grab == null || grab.GrabPoints == null) {
                return;
            }

            for (int i = grab.GrabPoints.Count - 1; i >= 0; i--) {
                if (grab.GrabPoints[i] == null) {
                    grab.GrabPoints.RemoveAt(i);
                }
            }

            foreach (var transform in grab.GrabPoints) {
                if (transform == null) {
                    continue;
                }

                var point = transform.GetComponent<GrabPoint>();
                if (point == null) {
                    point = transform.gameObject.AddComponent<GrabPoint>();
                }

                point.LeftHandIsValid = true;
                point.RightHandIsValid = true;
                point.InvertLeftHand = true;
                point.MaxDegreeDifferenceAllowed = 360f;
                if (point.handPoseType == HandPoseType.HandPose && point.SelectedHandPose == null) {
                    point.handPoseType = HandPoseType.AutoPoseOnce;
                }
            }
        }

        static void ConfigureGrabbableChildren(Grabbable grab) {
            if (grab == null) {
                return;
            }

            foreach (var collider in grab.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.gameObject == grab.gameObject || collider.GetComponent<SnapZone>() != null) {
                    continue;
                }

                var owner = collider.GetComponentInParent<Grabbable>();
                if (owner != grab) {
                    continue;
                }

                var child = collider.GetComponent<GrabbableChild>();
                if (child == null) {
                    child = collider.gameObject.AddComponent<GrabbableChild>();
                }

                child.ParentGrabbable = grab;
            }
        }

        static void EnsureSceneDamageBridges(Transform sceneRoot) {
            foreach (var health in sceneRoot.GetComponentsInChildren<OGHealth>(true)) {
                if (health == null || !health.name.Contains("Enemy")) {
                    continue;
                }

                foreach (var collider in health.GetComponentsInChildren<Collider>(true)) {
                    if (collider == null || collider.isTrigger) {
                        continue;
                    }

                    var bridge = collider.GetComponent<OGBNGDamageBridge>();
                    if (bridge == null) {
                        bridge = collider.gameObject.AddComponent<OGBNGDamageBridge>();
                    }

                    bridge.targetHealth = health;
                    bridge.Health = health.maxHealth;
                    bridge.DestroyOnDeath = false;
                    bridge.Respawn = false;
                    bridge.SelfDestruct = false;
                    bridge.logHits = true;
                }
            }
        }

        static GameObject CreateMissingMarker(BNGTutorialWeaponSpec spec, Transform parent) {
            var marker = CreateCube(parent, spec.DisplayName + "_Missing", spec.Position, Vector3.one * 0.35f, Material("OG_BNGTutorial_Missing", Color.magenta));
            CreateLabel(parent, "缺少：" + spec.DisplayName, spec.Position + Vector3.up * 0.6f, 0.5f);
            return marker;
        }

        static GameObject CreateSupplyMissingMarker(BNGTutorialSupplySpec spec, Transform parent) {
            var marker = CreateCube(parent, SupplyObjectName(spec.Id), spec.Position, Vector3.one * 0.25f, Material("OG_BNGTutorial_Missing", Color.magenta));
            CreateLabel(parent, "缺少：" + spec.DisplayName, spec.Position + Vector3.up * 0.5f, 0.4f);
            ConfigureGenericGrabbable(marker, 0.12f, GrabType.Precise, null);
            return marker;
        }

        static GameObject CreateCube(Transform parent, string name, Vector3 position, Vector3 scale, Material material) {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, true);
            cube.transform.position = position;
            cube.transform.localScale = scale;
            var renderer = cube.GetComponent<Renderer>();
            if (renderer != null) {
                renderer.sharedMaterial = material;
            }

            return cube;
        }

        static void CreateLabel(Transform parent, string text, Vector3 position, float fontSize) {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, true);
            go.transform.position = position;

            var label = go.AddComponent<OGPrototypeLabel>();
            label.label = text;
            label.localOffset = Vector3.zero;
            label.fontAsset = OGTMPFontAssetUtility.GetOrCreateFontAsset();
            label.fontSize = fontSize;
            label.EnsureText();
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
            if (material.HasProperty("_BaseColor")) {
                material.SetColor("_BaseColor", color);
            }
            else if (material.HasProperty("_Color")) {
                material.SetColor("_Color", color);
            }

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void EnsureFolders() {
            Directory.CreateDirectory(DataPath);
            Directory.CreateDirectory(MaterialsPath);
        }

        static Vector3 RackSlot(int column, int row, float height) {
            Vector3 center;
            if (row == 0) {
                center = new Vector3(-3.8f, height, 0.7f);
            }
            else if (row == 1) {
                center = new Vector3(2.2f, height, 0.7f);
            }
            else {
                center = new Vector3(-3.8f, height, 3.4f);
            }

            int localColumn = column % 3;
            int localRow = column / 3;
            return center + new Vector3((localColumn - 1) * 1.65f, 0f, (localRow - 0.5f) * 0.78f);
        }

        static Vector3 AmmoSlot(int column) {
            int localColumn = column % 4;
            int localRow = column / 4;
            return new Vector3(2.2f + (localColumn - 1.5f) * 1.25f, 1.04f, 3.4f + (localRow - 0.5f) * 0.68f);
        }

        static Vector3 SupplyPackSlot(int column) {
            int localColumn = column % 3;
            int localRow = column / 3;
            return new Vector3(-3.8f + (localColumn - 1) * 1.55f, 1.02f, 6.1f + (localRow - 0.5f) * 0.68f);
        }

        static Vector3 ToolSlot(int column) {
            int localColumn = column % 4;
            int localRow = column / 4;
            return new Vector3(2.2f + (localColumn - 1.5f) * 1.4f, 1.08f, 6.1f + (localRow - 0.5f) * 0.68f);
        }

        static Vector3 GunEuler() {
            return new Vector3(0f, 90f, 0f);
        }

        static Vector3 BladeEuler() {
            return new Vector3(0f, 0f, 85f);
        }

        static string SupplyObjectName(string id) {
            return "OG_Tutorial_BNGAmmo_" + id;
        }

        static string InventoryPackObjectName(string id) {
            return "OG_Tutorial_AmmoPack_" + id;
        }

        static string ToolObjectName(string id) {
            return "OG_Tutorial_Tool_" + id;
        }

        static void WriteReport(string status, int errors, int warnings, string detail = "") {
            var report = new StringBuilder();
            report.AppendLine("# OneGame BNG Tutorial Weapons Report");
            report.AppendLine();
            report.AppendLine("- Status: " + status);
            report.AppendLine("- Scene: `" + ScenePath + "`");
            report.AppendLine("- Rack: `" + RackName + "`");
            report.AppendLine("- Weapons configured: " + Weapons.Length);
            report.AppendLine("- BNG ammo supplies configured: " + BngAmmoSupplies.Length);
            report.AppendLine("- Inventory supply packs configured: " + InventorySupplies.Length);
            report.AppendLine("- Life tools configured: " + LifeTools.Length);
            report.AppendLine("- Display tables configured: 6");
            report.AppendLine("- Errors: " + errors);
            report.AppendLine("- Warnings: " + warnings);
            report.AppendLine();
            report.AppendLine("## Mounted BNG Prefabs");
            report.AppendLine();
            foreach (var weapon in Weapons) {
                report.AppendLine("- `" + weapon.PrefabPath + "` -> `" + weapon.DisplayName + "`");
            }

            report.AppendLine();
            report.AppendLine("## BNG Ammo Supplies");
            report.AppendLine();
            foreach (var supply in BngAmmoSupplies) {
                report.AppendLine("- `" + supply.PrefabPath + "` -> `" + supply.DisplayName + "`");
            }

            report.AppendLine();
            report.AppendLine("## Inventory Supply Packs");
            report.AppendLine();
            foreach (var supply in InventorySupplies) {
                report.AppendLine("- `" + supply.ItemId + "` -> `" + supply.DisplayName + "`");
            }

            report.AppendLine();
            report.AppendLine("## Life Tools");
            report.AppendLine();
            foreach (var tool in LifeTools) {
                string source = string.IsNullOrEmpty(tool.PrefabPath) ? "OneGame greybox" : tool.PrefabPath;
                report.AppendLine("- `" + tool.Id + "` -> `" + tool.DisplayName + "` (`" + source + "`)");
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

        struct BNGTutorialWeaponSpec {
            public readonly string Id;
            public readonly string DisplayName;
            public readonly string PrefabPath;
            public readonly float Damage;
            public readonly Vector3 Position;
            public readonly Vector3 Euler;

            public BNGTutorialWeaponSpec(string id, string displayName, string prefabPath, float damage, Vector3 position, Vector3 euler) {
                Id = id;
                DisplayName = displayName;
                PrefabPath = prefabPath;
                Damage = damage;
                Position = position;
                Euler = euler;
            }
        }

        struct BNGTutorialSupplySpec {
            public readonly string Id;
            public readonly string DisplayName;
            public readonly string PrefabPath;
            public readonly Vector3 Position;
            public readonly Vector3 Euler;
            public readonly float Scale;

            public BNGTutorialSupplySpec(string id, string displayName, string prefabPath, Vector3 position, Vector3 euler, float scale) {
                Id = id;
                DisplayName = displayName;
                PrefabPath = prefabPath;
                Position = position;
                Euler = euler;
                Scale = scale;
            }
        }

        struct BNGTutorialPickupSpec {
            public readonly string ItemId;
            public readonly string DisplayName;
            public readonly int Count;
            public readonly int MaxStack;
            public readonly Vector3 Position;
            public readonly Color Color;

            public BNGTutorialPickupSpec(string itemId, string displayName, int count, int maxStack, Vector3 position, Color color) {
                ItemId = itemId;
                DisplayName = displayName;
                Count = count;
                MaxStack = maxStack;
                Position = position;
                Color = color;
            }
        }

        enum BNGTutorialToolShape {
            Axe,
            Hammer,
            Pickaxe,
            Hoe,
            Sickle,
            FishingRod,
            Torch
        }

        struct BNGTutorialToolSpec {
            public readonly string Id;
            public readonly string DisplayName;
            public readonly string PrefabPath;
            public readonly Vector3 Position;
            public readonly Color Color;
            public readonly BNGTutorialToolShape Shape;
            public readonly float Damage;

            public BNGTutorialToolSpec(string id, string displayName, Vector3 position, Color color, BNGTutorialToolShape shape, float damage) {
                Id = id;
                DisplayName = displayName;
                PrefabPath = string.Empty;
                Position = position;
                Color = color;
                Shape = shape;
                Damage = damage;
            }

            public BNGTutorialToolSpec(string id, string displayName, string prefabPath, Vector3 position, Color color, BNGTutorialToolShape shape, float damage) {
                Id = id;
                DisplayName = displayName;
                PrefabPath = prefabPath;
                Position = position;
                Color = color;
                Shape = shape;
                Damage = damage;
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
