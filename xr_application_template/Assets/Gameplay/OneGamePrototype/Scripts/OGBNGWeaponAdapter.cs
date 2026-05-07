using System.Collections.Generic;
using BNG;
using UnityEngine;

namespace OneGamePrototype {

    [DisallowMultipleComponent]
    public class OGBNGWeaponAdapter : MonoBehaviour {
        public string weaponId = "bng_weapon";
        public float damage = 25f;
        public bool forceInfiniteAmmo = true;
        public bool forceRaycastMode = true;
        public bool enableMeleeFallback = true;
        public bool enableAdaptiveGrip = true;
        public bool createFallbackGripPoint = true;
        public float meleeMinHitVelocity = 0.15f;
        public float meleeManualAttackRadius = 0.8f;
        public float meleeManualAttackDistance = 1.7f;

        void Awake() {
            ApplyConfiguration();
        }

        void OnValidate() {
            damage = Mathf.Max(0f, damage);
            meleeMinHitVelocity = Mathf.Max(0f, meleeMinHitVelocity);
            meleeManualAttackRadius = Mathf.Max(0.05f, meleeManualAttackRadius);
            meleeManualAttackDistance = Mathf.Max(0.1f, meleeManualAttackDistance);
        }

        [ContextMenu("Apply BNG Weapon Adapter")]
        public void ApplyConfiguration() {
            ApplyDefinition();
            ConfigureGrabbables();

            var raycastWeapons = GetComponentsInChildren<RaycastWeapon>(true);
            foreach (var weapon in raycastWeapons) {
                ConfigureRaycastWeapon(weapon);
            }

            foreach (var collider in GetComponentsInChildren<DamageCollider>(true)) {
                collider.Damage = damage;
                collider.MinForce = Mathf.Max(0.05f, meleeMinHitVelocity);
            }

            if (raycastWeapons.Length == 0 && enableMeleeFallback) {
                ConfigureMeleeWeapon();
            }
        }

        void ConfigureGrabbables() {
            var primary = FindPrimaryWeaponGrabbable();
            foreach (var grab in GetComponentsInChildren<Grabbable>(true)) {
                if (grab == null || grab.GetComponent<SnapZone>() != null) {
                    continue;
                }

                grab.CanBeSnappedToSnapZone = true;
                grab.MakeChildCollidersGrabbable = true;
                if (grab.RemoteGrabDistance < 2.5f) {
                    grab.RemoteGrabDistance = 2.5f;
                }

                ConfigureGrabbableChildren(grab);
                if (enableAdaptiveGrip && grab == primary) {
                    ConfigureAdaptiveGrip(grab);
                }
            }
        }

        Grabbable FindPrimaryWeaponGrabbable() {
            Grabbable best = null;
            int bestScore = int.MinValue;
            foreach (var grab in GetComponentsInChildren<Grabbable>(true)) {
                if (grab == null || grab.GetComponent<SnapZone>() != null) {
                    continue;
                }

                int score = 0;
                string objectName = grab.name;
                if (grab.transform == transform) {
                    score += 120;
                }

                if (grab.GetComponent<RaycastWeapon>() != null || grab.GetComponentInChildren<RaycastWeapon>(true) != null) {
                    score += 70;
                }

                if (grab.GetComponent<OGWeapon>() != null) {
                    score += 40;
                }

                if (ContainsAny(objectName, "weapon", "pistol", "rifle", "shotgun", "katana", "knife", "staff", "launcher", "revolver", "sword")) {
                    score += 30;
                }

                if (ContainsAny(objectName, "clip", "magazine", "mag", "bullet", "shell", "casing", "slide", "bolt", "trigger", "safety", "snap")) {
                    score -= 90;
                }

                if (grab.OtherGrabbableMustBeGrabbed != null) {
                    score -= 60;
                }

                if (score > bestScore) {
                    bestScore = score;
                    best = grab;
                }
            }

            return best;
        }

        void ConfigureAdaptiveGrip(Grabbable grab) {
            if (grab == null) {
                return;
            }

            grab.SnapHandModel = true;
            grab.GrabMechanic = GrabType.Snap;
            if (grab.GrabPoints == null) {
                grab.GrabPoints = new List<Transform>();
            }

            for (int i = grab.GrabPoints.Count - 1; i >= 0; i--) {
                if (grab.GrabPoints[i] == null) {
                    grab.GrabPoints.RemoveAt(i);
                }
            }

            if (grab.GrabPoints.Count == 0) {
                AddNamedGripPoints(grab);
            }

            if (grab.GrabPoints.Count == 0 && createFallbackGripPoint) {
                var fallback = CreateFallbackGripPoint(grab);
                if (fallback != null) {
                    grab.GrabPoints.Add(fallback);
                }
            }

            bool gunLike = LooksLikeGun(grab.name) || LooksLikeGun(name) || GetComponentsInChildren<RaycastWeapon>(true).Length > 0;
            if (grab.handPoseType == HandPoseType.HandPose && grab.SelectedHandPose == null) {
                grab.handPoseType = HandPoseType.AutoPoseOnce;
            }

            if (grab.handPoseType == HandPoseType.AnimatorID && grab.CustomHandPose == HandPoseId.Default) {
                grab.CustomHandPose = gunLike ? HandPoseId.PistolGrip : HandPoseId.Generic;
            }

            foreach (var point in grab.GrabPoints) {
                ConfigureGripPoint(point, gunLike);
            }
        }

        void AddNamedGripPoints(Grabbable grab) {
            foreach (var child in grab.GetComponentsInChildren<Transform>(true)) {
                if (child == null || child == grab.transform) {
                    continue;
                }

                string childName = child.name;
                if (!ContainsAny(childName, "grab", "grip", "handle", "hold", "hand")) {
                    continue;
                }

                if (ContainsAny(childName, "snap", "mag", "clip", "bullet", "shell", "casing", "slide", "bolt", "trigger", "safety", "muzzle", "barrel", "scope", "laser")) {
                    continue;
                }

                if (!grab.GrabPoints.Contains(child)) {
                    grab.GrabPoints.Add(child);
                }

                if (grab.GrabPoints.Count >= 4) {
                    return;
                }
            }
        }

        Transform CreateFallbackGripPoint(Grabbable grab) {
            var go = new GameObject("OG_AdaptiveGrip_Main");
            go.transform.SetParent(grab.transform, false);
            go.transform.localPosition = EstimateGripLocalPosition(grab);
            go.transform.localRotation = Quaternion.identity;
            ConfigureGripPoint(go.transform, LooksLikeGun(grab.name) || LooksLikeGun(name));
            return go.transform;
        }

        static Vector3 EstimateGripLocalPosition(Grabbable grab) {
            Bounds bounds;
            if (!TryGetLocalBounds(grab.transform, out bounds)) {
                return Vector3.zero;
            }

            Vector3 position = bounds.center;
            position.y = bounds.center.y - bounds.extents.y * 0.2f;

            if (bounds.size.x >= bounds.size.z) {
                position.x = bounds.center.x - bounds.extents.x * 0.2f;
            }
            else {
                position.z = bounds.center.z - bounds.extents.z * 0.2f;
            }

            return position;
        }

        static bool TryGetLocalBounds(Transform root, out Bounds bounds) {
            bounds = new Bounds(Vector3.zero, Vector3.one * 0.2f);
            bool hasBounds = false;

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) {
                if (renderer == null || !renderer.enabled) {
                    continue;
                }

                Bounds world = renderer.bounds;
                EncapsulateWorldBounds(root, world, ref bounds, ref hasBounds);
            }

            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.isTrigger) {
                    continue;
                }

                Bounds world = collider.bounds;
                EncapsulateWorldBounds(root, world, ref bounds, ref hasBounds);
            }

            return hasBounds;
        }

        static void EncapsulateWorldBounds(Transform root, Bounds worldBounds, ref Bounds localBounds, ref bool hasBounds) {
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;
            Vector3[] corners = {
                new Vector3(min.x, min.y, min.z),
                new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z),
                new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z)
            };

            foreach (var corner in corners) {
                Vector3 local = root.InverseTransformPoint(corner);
                if (!hasBounds) {
                    localBounds = new Bounds(local, Vector3.zero);
                    hasBounds = true;
                }
                else {
                    localBounds.Encapsulate(local);
                }
            }
        }

        static void ConfigureGripPoint(Transform point, bool gunLike) {
            if (point == null) {
                return;
            }

            var grabPoint = point.GetComponent<GrabPoint>();
            if (grabPoint == null) {
                grabPoint = point.gameObject.AddComponent<GrabPoint>();
            }

            grabPoint.LeftHandIsValid = true;
            grabPoint.RightHandIsValid = true;
            grabPoint.InvertLeftHand = true;
            grabPoint.MaxDegreeDifferenceAllowed = 360f;
            if (grabPoint.handPoseType == HandPoseType.HandPose && grabPoint.SelectedHandPose == null) {
                grabPoint.handPoseType = HandPoseType.AutoPoseOnce;
            }

            if (grabPoint.handPoseType == HandPoseType.AnimatorID && grabPoint.HandPose == HandPoseId.Default) {
                grabPoint.HandPose = gunLike ? HandPoseId.PistolGrip : HandPoseId.Generic;
            }
        }

        static bool LooksLikeGun(string value) {
            return ContainsAny(value, "gun", "pistol", "rifle", "shotgun", "revolver", "launcher");
        }

        static bool ContainsAny(string value, params string[] tokens) {
            if (string.IsNullOrEmpty(value) || tokens == null) {
                return false;
            }

            foreach (var token in tokens) {
                if (!string.IsNullOrEmpty(token) && value.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0) {
                    return true;
                }
            }

            return false;
        }

        void ConfigureGrabbableChildren(Grabbable grab) {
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

        void ConfigureRaycastWeapon(RaycastWeapon weapon) {
            if (weapon == null) {
                return;
            }

            weapon.Damage = damage;
            weapon.SafetyOn = false;
            weapon.ValidLayers = Physics.AllLayers;

            if (forceRaycastMode) {
                weapon.AlwaysFireProjectile = false;
            }

            if (forceInfiniteAmmo) {
                weapon.ReloadMethod = ReloadType.InfiniteAmmo;
                weapon.MustChamberRounds = false;
                weapon.AutoChamberRounds = true;
                weapon.BulletInChamber = true;
                weapon.EmptyBulletInChamber = false;
                weapon.InternalAmmo = Mathf.Max(weapon.InternalAmmo, weapon.MaxInternalAmmo);
            }
        }

        void ConfigureMeleeWeapon() {
            var weapon = GetComponent<OGWeapon>();
            if (weapon == null) {
                weapon = gameObject.AddComponent<OGWeapon>();
            }

            weapon.weaponId = weaponId;
            weapon.damage = damage;
            weapon.minHitVelocity = meleeMinHitVelocity;
            weapon.manualAttackRadius = meleeManualAttackRadius;
            weapon.manualAttackDistance = meleeManualAttackDistance;
            weapon.pickupMessage = "已拿起 BNG 武器：";

            ConfigureWeaponHitboxes(weapon);
        }

        void ApplyDefinition() {
            var definition = OGDefinitionCatalog.FindWeapon(weaponId);
            if (definition == null) {
                return;
            }

            damage = definition.damage;
            meleeMinHitVelocity = definition.minHitVelocity;
            meleeManualAttackRadius = definition.manualAttackRadius;
            meleeManualAttackDistance = definition.manualAttackDistance;
        }

        void ConfigureWeaponHitboxes(OGWeapon weapon) {
            foreach (var collider in GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.isTrigger || collider.GetComponent<SnapZone>() != null) {
                    continue;
                }

                var hitbox = collider.GetComponent<OGWeaponHitbox>();
                if (hitbox == null) {
                    hitbox = collider.gameObject.AddComponent<OGWeaponHitbox>();
                }

                hitbox.owner = weapon;
            }
        }
    }
}
