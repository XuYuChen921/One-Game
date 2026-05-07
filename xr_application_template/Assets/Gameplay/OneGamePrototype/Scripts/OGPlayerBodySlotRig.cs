using System;
using System.Collections;
using System.Collections.Generic;
using BNG;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    [DisallowMultipleComponent]
    public class OGPlayerBodySlotRig : MonoBehaviour {
        public const int ExpectedSlotCount = 8;

        static OGPlayerBodySlotRig current;

        readonly Dictionary<string, OGBodySlotPoint> slots = new Dictionary<string, OGBodySlotPoint>();
        readonly HashSet<string> bodySlotIds = new HashSet<string>();
        readonly List<OGBodySlotLayoutSpec> authoringSlotSpecs = new List<OGBodySlotLayoutSpec>();
        Transform slotRoot;
        BNGPlayerController boundPlayer;
        Camera cachedCamera;
        bool restoredSavedSlots;

        public int BodySlotCount { get { return slots.Count; } }
        public int DefaultBodySlotCount { get; private set; }
        public int ActiveDefaultBodySlotCount { get; private set; }
        public int ActiveDefaultBodySlotVisualCount { get; private set; }

        public static OGPlayerBodySlotRig Require() {
            if (current != null) {
                return current;
            }

            var existing = FindObjectOfType<OGPlayerBodySlotRig>(true);
            if (existing != null) {
                current = existing;
                return current;
            }

            var root = new GameObject("OG_PlayerBodySlotRig");
            current = root.AddComponent<OGPlayerBodySlotRig>();
            return current;
        }

        void Awake() {
            if (current != null && current != this) {
                Destroy(gameObject);
                return;
            }

            current = this;
            if (Application.isPlaying) {
                DontDestroyOnLoad(gameObject);
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }

            EnsureSlots();
        }

        void OnDestroy() {
            if (current == this) {
                current = null;
            }

            if (Application.isPlaying) {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
            }
        }

        void OnApplicationQuit() {
            SaveSlotSnapshot();
        }

        void LateUpdate() {
            if (boundPlayer == null) {
                BindPlayer(FindObjectOfType<BNGPlayerController>(true));
            }

            UpdateBodyPose();
        }

        public void BindPlayer(BNGPlayerController player) {
            BindPlayer(player, null);
        }

        public void BindPlayer(BNGPlayerController player, IEnumerable<OGBodySlotAnchor> authoringSlots) {
            CaptureAuthoringSlots(authoringSlots);
            EnsureSlots();
            if (player == null) {
                return;
            }

            boundPlayer = player;
            cachedCamera = Camera.main;
            DisableDefaultBodySlots(player);
            UpdateBodyPose();
            RestoreSavedSlotsIfNeeded();
        }

        public IEnumerable<OGBodySlotPoint> GetSlots() {
            return slots.Values;
        }

        public bool IsBodySlotId(string slotId) {
            return bodySlotIds.Contains(slotId);
        }

        public void NotifySlotChanged(OGBodySlotPoint slot, Grabbable item) {
            SaveSlotSnapshot();
        }

        public void NotifySlotDetached(OGBodySlotPoint slot, Grabbable item) {
            if (Application.isPlaying && item != null && item.transform.parent == null) {
                Scene activeScene = SceneManager.GetActiveScene();
                if (activeScene.IsValid()) {
                    SceneManager.MoveGameObjectToScene(item.gameObject, activeScene);
                }
            }

            SaveSlotSnapshot();
        }

        public void SaveSlotSnapshot() {
            if (!Application.isPlaying) {
                return;
            }

            var state = OGGameState.Current;
            if (state == null || state.data == null) {
                return;
            }

            if (state.data.bodySlots == null) {
                state.data.bodySlots = new List<OGBodySlotSaveItem>();
            }

            for (int i = state.data.bodySlots.Count - 1; i >= 0; i--) {
                if (IsBodySlotId(state.data.bodySlots[i].slotId)) {
                    state.data.bodySlots.RemoveAt(i);
                }
            }

            foreach (var slot in slots.Values) {
                var zone = slot != null ? slot.snapZone : null;
                if (zone == null || zone.HeldItem == null) {
                    continue;
                }

                OGBodySlotSaveItem item;
                if (TryCaptureSlotItem(slot.slotId, zone.HeldItem, out item)) {
                    state.data.bodySlots.Add(item);
                }
            }

            state.Save();
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            StartCoroutine(RebindNextFrame());
        }

        IEnumerator RebindNextFrame() {
            yield return null;
            BindPlayer(FindObjectOfType<BNGPlayerController>(true));
        }

        void EnsureSlots() {
            if (slotRoot == null) {
                slotRoot = new GameObject("OG_BodySlots").transform;
                slotRoot.SetParent(transform, false);
            }

            foreach (var spec in ActiveSlotSpecs()) {
                CreateSlot(spec);
            }
        }

        void CreateSlot(OGBodySlotLayoutSpec spec) {
            string slotId = spec.slotId;
            Vector3 localPosition = spec.localPosition;
            Vector3 localXZ = new Vector3(localPosition.x, 0f, localPosition.z);
            float heightRatio = Mathf.Clamp(localPosition.y / OGBodySlotLayoutDefaults.ReferenceHeight, 0.1f, 1.2f);
            float minHeight = Mathf.Min(spec.minHeight, localPosition.y);
            float maxHeight = Mathf.Max(spec.maxHeight, localPosition.y);
            float radius = Mathf.Clamp(spec.radius, 0.05f, 0.2f);

            bodySlotIds.Add(slotId);
            if (slots.ContainsKey(slotId)) {
                var existing = slots[slotId];
                if (existing != null) {
                    var existingSphere = existing.GetComponent<SphereCollider>();
                    if (existingSphere != null) {
                        existingSphere.radius = radius;
                    }

                    existing.Configure(this, slotId, localXZ, heightRatio, minHeight, maxHeight, existing.snapZone);
                    if (existing.visual != null) {
                        existing.visual.SetRadius(radius);
                    }
                }

                return;
            }

            var go = new GameObject("OG_BodySlot_" + slotId);
            go.layer = 2;
            go.transform.SetParent(slotRoot, false);

            var collider = go.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.radius = radius;

            var trigger = go.AddComponent<GrabbablesInTrigger>();
            trigger.FireGrabbableEvents = false;
            trigger.CheckRemoteGrabbables = false;
            trigger.RaycastRemoteGrabbables = false;

            var zone = go.AddComponent<SnapZone>();
            zone.AutoSnapItem = false;
            zone.CanDropItem = true;
            zone.CanRemoveItem = true;
            zone.ScaleItem = 1f;
            zone.DisableColliders = true;
            zone.ParentObjectToSnapZone = true;
            zone.DuplicateItemOnGrab = false;
            zone.MaxDropTime = 0f;
            zone.OnlyAllowNames = new List<string>();
            zone.ExcludeTransformNames = new List<string>();
            zone.OnSnapEvent = new GrabbableEvent();
            zone.OnDetachEvent = new GrabbableEvent();

            var proxyGrab = go.AddComponent<Grabbable>();
            proxyGrab.GrabMechanic = GrabType.Precise;
            proxyGrab.GrabPhysics = GrabPhysics.Kinematic;
            proxyGrab.GrabButton = GrabButton.Grip;
            proxyGrab.Grabtype = HoldType.HoldDown;
            proxyGrab.CanBeSnappedToSnapZone = false;
            proxyGrab.RemoteGrabbable = false;
            proxyGrab.CanBeDropped = true;
            proxyGrab.HideHandGraphics = false;
            proxyGrab.ParentToHands = false;

            var action = go.AddComponent<GrabAction>();
            action.OnGrabEvent = new GrabberEvent();
            action.OnGrabEvent.AddListener(zone.GrabEquipped);

            var proxy = go.AddComponent<OGBodySlotGrabProxy>();
            proxy.snapZone = zone;

            var point = go.AddComponent<OGBodySlotPoint>();
            point.Configure(this, slotId, localXZ, heightRatio, minHeight, maxHeight, zone);
            point.visual = OGBodySlotVisual.Create(go.transform, slotId, radius);
            zone.OnSnapEvent.AddListener(point.HandleSnap);
            zone.OnDetachEvent.AddListener(point.HandleDetach);
            slots.Add(slotId, point);
        }

        void CaptureAuthoringSlots(IEnumerable<OGBodySlotAnchor> authoringSlots) {
            authoringSlotSpecs.Clear();
            if (authoringSlots == null) {
                return;
            }

            var overrides = new Dictionary<string, OGBodySlotLayoutSpec>();
            foreach (var anchor in authoringSlots) {
                if (anchor == null || string.IsNullOrEmpty(anchor.slotId) || !OGBodySlotLayoutDefaults.IsKnownSlotId(anchor.slotId)) {
                    continue;
                }

                overrides[anchor.slotId] = anchor.ToLayoutSpec();
            }

            if (overrides.Count == 0) {
                return;
            }

            foreach (var slot in OGBodySlotLayoutDefaults.Slots) {
                OGBodySlotLayoutSpec authored;
                authoringSlotSpecs.Add(overrides.TryGetValue(slot.slotId, out authored) ? authored : slot);
            }
        }

        IEnumerable<OGBodySlotLayoutSpec> ActiveSlotSpecs() {
            return authoringSlotSpecs.Count > 0 ? authoringSlotSpecs : OGBodySlotLayoutDefaults.Slots;
        }

        void DisableDefaultBodySlots(BNGPlayerController player) {
            DefaultBodySlotCount = 0;
            ActiveDefaultBodySlotCount = 0;
            ActiveDefaultBodySlotVisualCount = 0;
            if (player == null) {
                return;
            }

            foreach (var zone in player.GetComponentsInChildren<SnapZone>(true)) {
                if (zone == null || zone.GetComponent<OGBodySlotPoint>() != null) {
                    continue;
                }

                DefaultBodySlotCount++;
                zone.enabled = false;
                DisableDefaultSlotVisuals(zone);

                var trigger = zone.GetComponent<GrabbablesInTrigger>();
                if (trigger != null) {
                    trigger.enabled = false;
                }

                var action = zone.GetComponent<GrabAction>();
                if (action != null) {
                    action.enabled = false;
                }

                var grab = zone.GetComponent<Grabbable>();
                if (grab != null) {
                    grab.enabled = false;
                }

                foreach (var collider in zone.GetComponents<Collider>()) {
                    if (collider != null && collider.isTrigger) {
                        collider.enabled = false;
                    }
                }
            }

            foreach (var zone in player.GetComponentsInChildren<SnapZone>(true)) {
                if (zone != null && zone.GetComponent<OGBodySlotPoint>() == null && zone.enabled) {
                    ActiveDefaultBodySlotCount++;
                }

                if (zone != null && zone.GetComponent<OGBodySlotPoint>() == null) {
                    ActiveDefaultBodySlotVisualCount += CountActiveDefaultSlotVisuals(zone);
                }
            }
        }

        static void DisableDefaultSlotVisuals(SnapZone zone) {
            if (zone == null) {
                return;
            }

            foreach (var helper in zone.GetComponentsInChildren<SnapZoneRingHelper>(true)) {
                if (helper != null) {
                    helper.enabled = false;
                }
            }

            foreach (var helper in zone.GetComponentsInChildren<RingHelper>(true)) {
                if (helper != null) {
                    helper.enabled = false;
                }
            }

            foreach (var helper in zone.GetComponentsInChildren<GrabRingHelper>(true)) {
                if (helper != null) {
                    helper.enabled = false;
                }
            }

            foreach (var canvas in zone.GetComponentsInChildren<Canvas>(true)) {
                if (canvas != null) {
                    canvas.enabled = false;
                }
            }

            foreach (var renderer in zone.GetComponentsInChildren<Renderer>(true)) {
                if (renderer != null) {
                    renderer.enabled = false;
                }
            }
        }

        static int CountActiveDefaultSlotVisuals(SnapZone zone) {
            if (zone == null) {
                return 0;
            }

            int count = 0;
            foreach (var helper in zone.GetComponentsInChildren<SnapZoneRingHelper>(true)) {
                if (helper != null && helper.enabled) {
                    count++;
                }
            }

            foreach (var helper in zone.GetComponentsInChildren<RingHelper>(true)) {
                if (helper != null && helper.enabled) {
                    count++;
                }
            }

            foreach (var helper in zone.GetComponentsInChildren<GrabRingHelper>(true)) {
                if (helper != null && helper.enabled) {
                    count++;
                }
            }

            foreach (var canvas in zone.GetComponentsInChildren<Canvas>(true)) {
                if (canvas != null && canvas.enabled) {
                    count++;
                }
            }

            foreach (var renderer in zone.GetComponentsInChildren<Renderer>(true)) {
                if (renderer != null && renderer.enabled) {
                    count++;
                }
            }

            return count;
        }

        void UpdateBodyPose() {
            if (boundPlayer == null || slotRoot == null) {
                return;
            }

            Transform playerTransform = boundPlayer.transform;
            if (cachedCamera == null) {
                cachedCamera = Camera.main;
            }

            Vector3 forward = playerTransform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f && cachedCamera != null) {
                forward = cachedCamera.transform.forward;
                forward.y = 0f;
            }

            if (forward.sqrMagnitude < 0.001f) {
                forward = Vector3.forward;
            }

            float height = 1.65f;
            if (cachedCamera != null) {
                height = Mathf.Clamp(cachedCamera.transform.position.y - playerTransform.position.y, 1.2f, 2.0f);
            }

            transform.position = playerTransform.position;
            transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);

            foreach (var slot in slots.Values) {
                if (slot == null) {
                    continue;
                }

                Vector3 local = slot.localXZOffset;
                local.y = Mathf.Clamp(height * slot.heightRatio, slot.minHeight, slot.maxHeight);
                slot.transform.localPosition = local;
                slot.transform.localRotation = Quaternion.identity;
                slot.transform.localScale = Vector3.one;
            }
        }

        void RestoreSavedSlotsIfNeeded() {
            if (!Application.isPlaying) {
                restoredSavedSlots = true;
                return;
            }

            if (restoredSavedSlots || HasAnyHeldSlotItem()) {
                restoredSavedSlots = true;
                return;
            }

            var state = OGGameState.Current;
            if (state == null || state.data == null) {
                return;
            }

            if (state.data.bodySlots == null || state.data.bodySlots.Count == 0) {
                restoredSavedSlots = true;
                return;
            }

            foreach (var saved in state.data.bodySlots) {
                if (saved == null || string.IsNullOrEmpty(saved.slotId) || !slots.ContainsKey(saved.slotId)) {
                    continue;
                }

                var created = CreateKnownSavedItem(saved);
                if (created == null) {
                    continue;
                }

                var grab = created.GetComponent<Grabbable>();
                if (grab == null) {
                    Destroy(created);
                    continue;
                }

                slots[saved.slotId].snapZone.GrabGrabbable(grab);
            }

            restoredSavedSlots = true;
        }

        bool HasAnyHeldSlotItem() {
            foreach (var slot in slots.Values) {
                if (slot != null && slot.snapZone != null && slot.snapZone.HeldItem != null) {
                    return true;
                }
            }

            return false;
        }

        bool TryCaptureSlotItem(string slotId, Grabbable grab, out OGBodySlotSaveItem item) {
            item = null;
            if (grab == null) {
                return false;
            }

            var weapon = grab.GetComponent<OGWeapon>();
            if (weapon != null) {
                item = new OGBodySlotSaveItem {
                    slotId = slotId,
                    itemKind = "weapon",
                    itemId = weapon.weaponId,
                    displayName = OGTextCatalog.ItemName(weapon.weaponId),
                    count = 1,
                    maxStack = 1,
                    durability = weapon.durability,
                    damage = weapon.damage,
                    quality = "普通"
                };

                var ranged = grab.GetComponent<OGRangedWeapon>();
                if (ranged != null) {
                    item.ammoItemId = ranged.ammoItemId;
                }

                return true;
            }

            var pickup = grab.GetComponent<OGPickupItem>();
            if (pickup != null) {
                item = new OGBodySlotSaveItem {
                    slotId = slotId,
                    itemKind = "pickup",
                    itemId = pickup.itemId,
                    displayName = pickup.itemName,
                    count = pickup.count,
                    maxStack = pickup.maxStack,
                    durability = pickup.durability,
                    quality = pickup.quality
                };
                return true;
            }

            return false;
        }

        GameObject CreateKnownSavedItem(OGBodySlotSaveItem saved) {
            if (saved.itemKind == "weapon") {
                return CreateRuntimeWeapon(saved);
            }

            if (saved.itemKind == "pickup") {
                return CreateRuntimePickup(saved);
            }

            return null;
        }

        GameObject CreateRuntimePickup(OGBodySlotSaveItem saved) {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "OG_BodySlot_Pickup_" + saved.itemId;
            go.transform.localScale = Vector3.one * 0.26f;
            ApplyMaterial(go, new Color(0.35f, 0.8f, 0.55f, 1f));

            var pickup = go.AddComponent<OGPickupItem>();
            pickup.itemId = saved.itemId;
            pickup.itemName = string.IsNullOrEmpty(saved.displayName) ? OGTextCatalog.ItemName(saved.itemId) : saved.displayName;
            pickup.count = Mathf.Max(1, saved.count);
            pickup.maxStack = Mathf.Max(1, saved.maxStack);
            pickup.durability = saved.durability <= 0f ? 100f : saved.durability;
            pickup.quality = string.IsNullOrEmpty(saved.quality) ? "普通" : saved.quality;
            pickup.destroyOnPickup = true;
            pickup.makeGrabbable = true;

            MakeRuntimeGrabbable(go, 0.25f);
            return go;
        }

        GameObject CreateRuntimeWeapon(OGBodySlotSaveItem saved) {
            string id = string.IsNullOrEmpty(saved.itemId) ? "sword" : saved.itemId;
            var weapon = new GameObject("OG_BodySlot_Weapon_" + id);
            OGWeapon weaponScript;

            if (id == "shield") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cube, "ShieldPlate", Vector3.zero, new Vector3(0.8f, 1f, 0.12f), new Color(0.25f, 0.45f, 0.9f, 1f));
                weapon.AddComponent<OGShield>();
                weaponScript = weapon.AddComponent<OGWeapon>();
                weaponScript.damage = saved.damage > 0f ? saved.damage : 2f;
            }
            else if (id == "bow") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "BowBody", Vector3.zero, new Vector3(0.08f, 1.2f, 0.08f), new Color(0.5f, 0.28f, 0.12f, 1f));
                var ranged = weapon.AddComponent<OGRangedWeapon>();
                ranged.ammoItemId = string.IsNullOrEmpty(saved.ammoItemId) ? "arrow_basic" : saved.ammoItemId;
                weaponScript = ranged;
                weaponScript.damage = saved.damage > 0f ? saved.damage : 10f;
            }
            else if (id == "staff") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "StaffBody", Vector3.zero, new Vector3(0.08f, 1.3f, 0.08f), new Color(0.5f, 0.28f, 0.12f, 1f));
                CreateChildPrimitive(weapon.transform, PrimitiveType.Sphere, "Focus", new Vector3(0f, 0.75f, 0f), Vector3.one * 0.25f, new Color(0.55f, 0.28f, 0.95f, 1f));
                var caster = weapon.AddComponent<OGSpellCaster>();
                caster.ammoItemId = string.Empty;
                weaponScript = caster;
                weaponScript.damage = saved.damage > 0f ? saved.damage : 18f;
            }
            else if (id == "gun") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.8f, 0.25f, 0.25f), Color.gray);
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "Barrel", new Vector3(0.55f, 0f, 0f), new Vector3(0.12f, 0.7f, 0.12f), Color.gray);
                var gun = weapon.AddComponent<OGGunWeapon>();
                gun.ammoItemId = string.IsNullOrEmpty(saved.ammoItemId) ? "bullet_basic" : saved.ammoItemId;
                gun.projectileSpeed = 35f;
                weaponScript = gun;
                weaponScript.damage = saved.damage > 0f ? saved.damage : 22f;
            }
            else {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, -0.35f, 0f), new Vector3(0.12f, 0.7f, 0.12f), new Color(0.5f, 0.28f, 0.12f, 1f));
                Vector3 headScale = id == "knife" ? new Vector3(0.15f, 0.6f, 0.08f) : new Vector3(0.25f, 0.9f, 0.1f);
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cube, "Head", new Vector3(0f, 0.25f, 0f), headScale, Color.gray);
                weaponScript = weapon.AddComponent<OGWeapon>();
                weaponScript.damage = saved.damage > 0f ? saved.damage : DefaultWeaponDamage(id);
            }

            weaponScript.weaponId = id;
            weaponScript.durability = saved.durability <= 0f ? 100f : saved.durability;
            MakeRuntimeGrabbable(weapon, 1f);
            ConfigureRuntimeWeaponHitboxes(weapon, weaponScript);
            return weapon;
        }

        static float DefaultWeaponDamage(string id) {
            if (id == "axe") {
                return 15f;
            }

            if (id == "hammer") {
                return 14f;
            }

            if (id == "knife") {
                return 8f;
            }

            return 12f;
        }

        static GameObject CreateChildPrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 localScale, Color color) {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            ApplyMaterial(go, color);
            OGModelColliderUtility.NormalizePrimitiveSolidCollider(go, type);
            return go;
        }

        static void MakeRuntimeGrabbable(GameObject target, float mass) {
            EnsureRootCollider(target);
            var body = target.GetComponent<Rigidbody>();
            if (body == null) {
                body = target.AddComponent<Rigidbody>();
            }

            body.mass = mass;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var grab = target.GetComponent<Grabbable>();
            if (grab == null) {
                grab = target.AddComponent<Grabbable>();
            }

            grab.GrabMechanic = GrabType.Precise;
            grab.GrabPhysics = GrabPhysics.Velocity;
            grab.GrabButton = GrabButton.Grip;
            grab.Grabtype = HoldType.HoldDown;
            grab.RemoteGrabbable = true;
            grab.RemoteGrabDistance = 3f;
            grab.CanBeSnappedToSnapZone = true;
            grab.MakeChildCollidersGrabbable = true;

            foreach (var collider in target.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.gameObject == target) {
                    continue;
                }

                var child = collider.GetComponent<GrabbableChild>();
                if (child == null) {
                    child = collider.gameObject.AddComponent<GrabbableChild>();
                }

                child.ParentGrabbable = grab;
            }
        }

        static void EnsureRootCollider(GameObject target) {
            if (target.GetComponent<Collider>() != null) {
                return;
            }

            var collider = target.AddComponent<BoxCollider>();
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) {
                collider.size = Vector3.one * 0.5f;
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) {
                bounds.Encapsulate(renderers[i].bounds);
            }

            collider.center = target.transform.InverseTransformPoint(bounds.center);
            Vector3 localSize = target.transform.InverseTransformVector(bounds.size);
            collider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
        }

        static void ConfigureRuntimeWeaponHitboxes(GameObject weapon, OGWeapon owner) {
            foreach (var collider in weapon.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.isTrigger) {
                    continue;
                }

                var hitbox = collider.GetComponent<OGWeaponHitbox>();
                if (hitbox == null) {
                    hitbox = collider.gameObject.AddComponent<OGWeaponHitbox>();
                }

                hitbox.owner = owner;
            }
        }

        static void ApplyMaterial(GameObject go, Color color) {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) {
                return;
            }

            var shader = Shader.Find("Standard");
            if (shader == null) {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (shader == null) {
                return;
            }

            var material = new Material(shader);
            if (material.HasProperty("_Color")) {
                material.color = color;
            }

            renderer.sharedMaterial = material;
        }
    }

    public class OGBodySlotPoint : MonoBehaviour {
        public string slotId;
        public Vector3 localXZOffset;
        public float heightRatio;
        public float minHeight;
        public float maxHeight;
        public float unsnapDropGraceSeconds = 0.35f;
        public float unsnapHoldFallbackSeconds = 3f;
        public SnapZone snapZone;
        public OGBodySlotVisual visual;
        OGPlayerBodySlotRig owner;
        GrabbablesInTrigger grabbablesInTrigger;
        Grabbable blockedItem;
        float originalMaxDropTime = 0f;
        float blockedStartedAt = -999f;
        bool blockedItemWasHeld;
        float lastManualActionTime = -999f;
        float nextGrabberRefreshTime;
        Grabber[] cachedGrabbers = new Grabber[0];
        readonly HashSet<Grabbable> checkedCandidates = new HashSet<Grabbable>();

        public void Configure(OGPlayerBodySlotRig rig, string id, Vector3 localXZ, float ratio, float min, float max, SnapZone zone) {
            owner = rig;
            slotId = id;
            localXZOffset = localXZ;
            heightRatio = ratio;
            minHeight = min;
            maxHeight = max;
            snapZone = zone;
            if (snapZone != null) {
                snapZone.AutoSnapItem = false;
                snapZone.MaxDropTime = 0f;
                originalMaxDropTime = snapZone.MaxDropTime;
            }

            grabbablesInTrigger = GetComponent<GrabbablesInTrigger>();
        }

        void Update() {
            UpdateUnsnapBlock();
            UpdateManualInteraction();
        }

        public void HandleSnap(Grabbable item) {
            OGBodySlotStoredItemState.MarkStored(item, slotId);

            if (visual != null) {
                visual.SetOccupied(true);
            }

            owner?.NotifySlotChanged(this, item);
        }

        public void HandleDetach(Grabbable item) {
            BeginUnsnapBlock(item);
            PrepareDetachedItem(item);
            if (visual != null) {
                visual.SetOccupied(false);
            }

            owner?.NotifySlotDetached(this, item);
        }

        void UpdateManualInteraction() {
            if (snapZone == null || Time.time - lastManualActionTime < 0.18f) {
                return;
            }

            if (snapZone.HeldItem == null) {
                Grabbable candidate;
                if (TryGetManualStoreCandidate(out candidate)) {
                    ManualStore(candidate);
                }

                return;
            }

            Grabber grabber;
            if (TryGetManualTakeGrabber(out grabber)) {
                lastManualActionTime = Time.time;
                snapZone.GrabEquipped(grabber);
            }
        }

        bool TryGetManualStoreCandidate(out Grabbable candidate) {
            candidate = null;
            if (!IsAnyConfirmDown()) {
                return false;
            }

            if (grabbablesInTrigger == null) {
                grabbablesInTrigger = GetComponent<GrabbablesInTrigger>();
            }

            if (grabbablesInTrigger == null || grabbablesInTrigger.NearbyGrabbables == null) {
                return false;
            }

            checkedCandidates.Clear();
            float bestDistance = float.MaxValue;
            foreach (var pair in grabbablesInTrigger.NearbyGrabbables) {
                var grab = pair.Value;
                if (!IsManualStoreCandidate(grab) || checkedCandidates.Contains(grab)) {
                    continue;
                }

                checkedCandidates.Add(grab);
                var primaryGrabber = grab.GetPrimaryGrabber();
                if (!ConfirmMatchesGrabber(primaryGrabber)) {
                    continue;
                }

                float distance = DistanceToGrabbable(grab);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    candidate = grab;
                }
            }

            return candidate != null;
        }

        bool IsManualStoreCandidate(Grabbable grab) {
            if (grab == null || grab == blockedItem || !grab.BeingHeld || !grab.CanBeSnappedToSnapZone || !grab.isActiveAndEnabled) {
                return false;
            }

            if (grab.GetComponent<SnapZone>() != null || grab.GetComponent<OGBodySlotGrabProxy>() != null) {
                return false;
            }

            if (grab.OtherGrabbableMustBeGrabbed != null) {
                return false;
            }

            return true;
        }

        void ManualStore(Grabbable candidate) {
            if (candidate == null || snapZone == null || snapZone.HeldItem != null) {
                return;
            }

            lastManualActionTime = Time.time;
            candidate.DropItem(false, false);
            snapZone.MaxDropTime = 0f;
            snapZone.AutoSnapItem = false;
            snapZone.GrabGrabbable(candidate);
        }

        bool TryGetManualTakeGrabber(out Grabber grabber) {
            grabber = null;
            if (!IsAnyConfirmDown()) {
                return false;
            }

            RefreshGrabbers();
            float bestDistance = float.MaxValue;
            foreach (var candidate in cachedGrabbers) {
                if (candidate == null || candidate.HoldingItem || !ConfirmMatchesGrabber(candidate)) {
                    continue;
                }

                float distance = Vector3.Distance(candidate.transform.position, transform.position);
                if (distance > ManualTakeDistance()) {
                    continue;
                }

                if (distance < bestDistance) {
                    bestDistance = distance;
                    grabber = candidate;
                }
            }

            return grabber != null;
        }

        void RefreshGrabbers() {
            if (Time.time < nextGrabberRefreshTime && cachedGrabbers != null) {
                return;
            }

            nextGrabberRefreshTime = Time.time + 0.35f;
            cachedGrabbers = FindObjectsOfType<Grabber>(true);
        }

        bool ConfirmMatchesGrabber(Grabber grabber) {
            var input = InputBridge.Instance;
            bool directKeyboard = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
            if (grabber == null) {
                return directKeyboard || (input != null && (input.AButtonDown || input.XButtonDown));
            }

            if (input == null) {
                return directKeyboard;
            }

            if (grabber.HandSide == ControllerHand.Left) {
                return input.XButtonDown || directKeyboard;
            }

            if (grabber.HandSide == ControllerHand.Right) {
                return input.AButtonDown || directKeyboard;
            }

            return input.AButtonDown || input.XButtonDown || directKeyboard;
        }

        static bool IsAnyConfirmDown() {
            var input = InputBridge.Instance;
            return (input != null && (input.AButtonDown || input.XButtonDown)) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
        }

        float ManualTakeDistance() {
            var sphere = GetComponent<SphereCollider>();
            float radius = sphere != null ? sphere.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z) : 0.22f;
            return Mathf.Max(0.32f, radius + 0.2f);
        }

        float DistanceToGrabbable(Grabbable grab) {
            if (grab == null) {
                return float.MaxValue;
            }

            float bestDistance = Vector3.Distance(transform.position, grab.transform.position);
            foreach (var collider in grab.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || !collider.enabled || collider.GetComponent<SnapZone>() != null) {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, collider.ClosestPoint(transform.position));
                if (distance < bestDistance) {
                    bestDistance = distance;
                }
            }

            return bestDistance;
        }

        void BeginUnsnapBlock(Grabbable item) {
            if (item == null || snapZone == null) {
                return;
            }

            blockedItem = item;
            blockedStartedAt = Time.time;
            blockedItemWasHeld = item.BeingHeld;
            snapZone.MaxDropTime = 0f;
        }

        void UpdateUnsnapBlock() {
            if (snapZone == null || blockedItem == null) {
                return;
            }

            if (snapZone.HeldItem == blockedItem) {
                snapZone.ReleaseAll();
            }

            if (blockedItem.BeingHeld) {
                blockedItemWasHeld = true;
                snapZone.MaxDropTime = 0f;
                return;
            }

            if (blockedItemWasHeld) {
                if (Time.time - blockedItem.LastDropTime < unsnapDropGraceSeconds) {
                    snapZone.MaxDropTime = 0f;
                    return;
                }

                EndUnsnapBlock();
                return;
            }

            if (Time.time - blockedStartedAt >= unsnapHoldFallbackSeconds) {
                EndUnsnapBlock();
            }
        }

        void EndUnsnapBlock() {
            if (snapZone != null) {
                snapZone.MaxDropTime = originalMaxDropTime;
            }

            blockedItem = null;
            blockedStartedAt = -999f;
            blockedItemWasHeld = false;
        }

        static void PrepareDetachedItem(Grabbable item) {
            if (item == null) {
                return;
            }

            OGBodySlotStoredItemState.MarkDetached(item);
            item.enabled = true;
            item.CanBeDropped = true;
            item.CanBeSnappedToSnapZone = true;
            item.UpdateOriginalParent(null);

            foreach (var collider in item.GetComponentsInChildren<Collider>(true)) {
                if (collider != null) {
                    collider.enabled = true;
                }
            }
        }
    }

    public class OGBodySlotStoredItemState : MonoBehaviour {
        [Serializable]
        class GrabbableSnapshot {
            public Grabbable grabbable;
            public bool enabled;
            public bool remoteGrabbable;
            public float remoteGrabDistance;
            public bool canBeSnappedToSnapZone;
        }

        [Serializable]
        class BehaviourSnapshot {
            public Behaviour behaviour;
            public bool enabled;
        }

        public string slotId;
        readonly List<GrabbableSnapshot> grabbables = new List<GrabbableSnapshot>();
        readonly List<BehaviourSnapshot> disabledBehaviours = new List<BehaviourSnapshot>();
        bool stored;

        public static void MarkStored(Grabbable rootGrab, string slotId) {
            if (rootGrab == null) {
                return;
            }

            var state = rootGrab.GetComponent<OGBodySlotStoredItemState>();
            if (state == null) {
                state = rootGrab.gameObject.AddComponent<OGBodySlotStoredItemState>();
            }

            state.Store(rootGrab, slotId);
        }

        public static void MarkDetached(Grabbable rootGrab) {
            if (rootGrab == null) {
                return;
            }

            var state = rootGrab.GetComponent<OGBodySlotStoredItemState>();
            if (state == null) {
                return;
            }

            state.Restore(rootGrab);
        }

        void Store(Grabbable rootGrab, string newSlotId) {
            if (stored) {
                return;
            }

            slotId = newSlotId;
            stored = true;
            grabbables.Clear();
            disabledBehaviours.Clear();

            foreach (var grab in rootGrab.GetComponentsInChildren<Grabbable>(true)) {
                if (grab == null || grab.GetComponent<SnapZone>() != null) {
                    continue;
                }

                grabbables.Add(new GrabbableSnapshot {
                    grabbable = grab,
                    enabled = grab.enabled,
                    remoteGrabbable = grab.RemoteGrabbable,
                    remoteGrabDistance = grab.RemoteGrabDistance,
                    canBeSnappedToSnapZone = grab.CanBeSnappedToSnapZone
                });

                grab.RemoteGrabbable = false;
                grab.CanBeSnappedToSnapZone = false;
                if (grab != rootGrab) {
                    grab.enabled = false;
                }
            }

            foreach (var weapon in rootGrab.GetComponentsInChildren<OGWeapon>(true)) {
                DisableBehaviourWhileStored(weapon);
            }

            foreach (var adapter in rootGrab.GetComponentsInChildren<OGBNGWeaponAdapter>(true)) {
                DisableBehaviourWhileStored(adapter);
            }
        }

        void DisableBehaviourWhileStored(Behaviour behaviour) {
            if (behaviour == null || !behaviour.enabled) {
                return;
            }

            disabledBehaviours.Add(new BehaviourSnapshot {
                behaviour = behaviour,
                enabled = behaviour.enabled
            });
            behaviour.enabled = false;
        }

        void Restore(Grabbable rootGrab) {
            foreach (var snapshot in grabbables) {
                if (snapshot == null || snapshot.grabbable == null) {
                    continue;
                }

                snapshot.grabbable.RemoteGrabbable = snapshot.remoteGrabbable;
                snapshot.grabbable.RemoteGrabDistance = snapshot.remoteGrabDistance;
                snapshot.grabbable.CanBeSnappedToSnapZone = snapshot.canBeSnappedToSnapZone;
                snapshot.grabbable.enabled = snapshot.grabbable == rootGrab ? true : snapshot.enabled;
            }

            foreach (var snapshot in disabledBehaviours) {
                if (snapshot == null || snapshot.behaviour == null) {
                    continue;
                }

                snapshot.behaviour.enabled = snapshot.enabled;
            }

            stored = false;
            slotId = string.Empty;
            grabbables.Clear();
            disabledBehaviours.Clear();
            Destroy(this);
        }
    }

    public class OGBodySlotGrabProxy : MonoBehaviour {
        public SnapZone snapZone;
        Grabbable proxyGrab;
        float lastGrabProxyTime = -999f;

        void Awake() {
            proxyGrab = GetComponent<Grabbable>();
        }

        void Update() {
            if (proxyGrab == null) {
                proxyGrab = GetComponent<Grabbable>();
            }

            if (proxyGrab == null || !proxyGrab.BeingHeld || snapZone == null || snapZone.HeldItem == null) {
                return;
            }

            if (Time.time - lastGrabProxyTime < 0.15f) {
                return;
            }

            var grabber = proxyGrab.GetPrimaryGrabber();
            if (grabber == null) {
                return;
            }

            lastGrabProxyTime = Time.time;
            proxyGrab.DropItem(grabber, false, false);
            snapZone.GrabEquipped(grabber);
        }
    }

    public class OGBodySlotVisual : MonoBehaviour {
        const int SegmentCount = 48;
        static Material sharedRingMaterial;

        public string slotId;
        public float radius = 0.13f;
        public float lineWidth = 0.008f;
        public Color emptyColor = new Color(0.15f, 0.92f, 1f, 0.55f);
        public Color occupiedColor = new Color(1f, 0.78f, 0.24f, 0.9f);

        LineRenderer line;
        Camera cachedCamera;
        bool occupied;

        public static OGBodySlotVisual Create(Transform parent, string slotId, float radius) {
            var visualGo = new GameObject("OG_BodySlotRing_" + slotId);
            visualGo.layer = 0;
            visualGo.transform.SetParent(parent, false);
            visualGo.transform.localPosition = Vector3.zero;
            visualGo.transform.localRotation = Quaternion.identity;
            visualGo.transform.localScale = Vector3.one;

            var visual = visualGo.AddComponent<OGBodySlotVisual>();
            visual.slotId = slotId;
            visual.radius = Mathf.Max(0.065f, radius * 0.82f);
            visual.BuildRing();
            return visual;
        }

        void Awake() {
            BuildRing();
        }

        void LateUpdate() {
            if (cachedCamera == null) {
                cachedCamera = Camera.main;
            }

            if (cachedCamera != null) {
                Vector3 toCamera = transform.position - cachedCamera.transform.position;
                if (toCamera.sqrMagnitude > 0.0001f) {
                    transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
                }
            }

            ApplyColor();
        }

        public void SetOccupied(bool value) {
            occupied = value;
            ApplyColor();
        }

        public void SetRadius(float value) {
            radius = Mathf.Max(0.065f, value * 0.82f);
            BuildRing();
        }

        public bool IsVisible() {
            return line != null && line.enabled && gameObject.activeInHierarchy;
        }

        void BuildRing() {
            if (line == null) {
                line = GetComponent<LineRenderer>();
                if (line == null) {
                    line = gameObject.AddComponent<LineRenderer>();
                }
            }

            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = SegmentCount;
            line.widthMultiplier = lineWidth;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.material = RequireRingMaterial();

            for (int i = 0; i < SegmentCount; i++) {
                float angle = Mathf.PI * 2f * i / SegmentCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }

            ApplyColor();
        }

        void ApplyColor() {
            if (line == null) {
                return;
            }

            Color color = occupied ? occupiedColor : emptyColor;
            line.startColor = color;
            line.endColor = color;
        }

        static Material RequireRingMaterial() {
            if (sharedRingMaterial != null) {
                return sharedRingMaterial;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null) {
                shader = Shader.Find("Standard");
            }

            sharedRingMaterial = new Material(shader);
            sharedRingMaterial.name = "OG_BodySlotRing_Runtime";
            if (sharedRingMaterial.HasProperty("_Color")) {
                sharedRingMaterial.color = Color.white;
            }

            return sharedRingMaterial;
        }
    }
}
