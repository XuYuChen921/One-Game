using System.Collections.Generic;
using UnityEngine;

namespace OneGamePrototype {

    public static class OGModelColliderUtility {
        const float MinimumBoxThickness = 0.04f;
        const float UniformScaleTolerance = 0.04f;
        const float InteractionTriggerPadding = 0.08f;
        const float DefaultSingleBoxWasteRatio = 1.35f;
        const float CompositeMergeWasteLimit = 0.28f;
        const int DefaultMaxCompositeBoxes = 4;

        public static bool IsAllowedSolidCollider(Collider collider) {
            if (collider == null || collider.isTrigger) {
                return true;
            }

            if (collider is BoxCollider) {
                return true;
            }

            return collider is SphereCollider && IsVisibleUniformSphere(collider.gameObject);
        }

        public static bool IsVisibleUniformSphere(GameObject target) {
            if (target == null) {
                return false;
            }

            var meshFilter = target.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null) {
                return false;
            }

            string meshName = meshFilter.sharedMesh.name;
            if (string.IsNullOrEmpty(meshName) || meshName.IndexOf("Sphere", System.StringComparison.OrdinalIgnoreCase) < 0) {
                return false;
            }

            return IsNearlyUniformScale(target.transform.lossyScale);
        }

        public static void NormalizePrimitiveSolidCollider(GameObject target, PrimitiveType primitiveType) {
            if (target == null) {
                return;
            }

            if (primitiveType == PrimitiveType.Sphere && IsVisibleUniformSphere(target)) {
                KeepSingleSphereCollider(target);
                return;
            }

            UseBoxColliderForVisibleModel(target);
        }

        public static void NormalizeExistingSolidColliders(GameObject target) {
            if (target == null) {
                return;
            }

            if (IsVisibleUniformSphere(target)) {
                KeepSingleSphereCollider(target);
                return;
            }

            UseBoxColliderForVisibleModel(target);
        }

        public static void UseBoxColliderForVisibleModel(GameObject target) {
            if (target == null) {
                return;
            }

            BoxCollider box = null;
            var colliders = target.GetComponents<Collider>();
            foreach (var collider in colliders) {
                if (collider == null || collider.isTrigger) {
                    continue;
                }

                if (collider is BoxCollider existingBox && box == null) {
                    box = existingBox;
                    continue;
                }

                SafeDestroy(collider);
            }

            if (box == null) {
                box = target.AddComponent<BoxCollider>();
            }

            box.isTrigger = false;
            FitBoxColliderToVisibleGeometry(box, target);
        }

        public static bool TryGetVisibleLocalBounds(GameObject target, out Bounds bounds) {
            bounds = new Bounds(Vector3.zero, Vector3.one);
            if (target == null) {
                return false;
            }

            var meshFilter = target.GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null) {
                bounds = meshFilter.sharedMesh.bounds;
                return true;
            }

            var renderer = target.GetComponent<Renderer>();
            if (renderer != null) {
                bounds = renderer.localBounds;
                return true;
            }

            var childRenderers = target.GetComponentsInChildren<Renderer>(true);
            if (childRenderers.Length == 0) {
                return false;
            }

            bool hasBounds = false;
            foreach (var childRenderer in childRenderers) {
                if (childRenderer == null) {
                    continue;
                }

                EncapsulateWorldBounds(target.transform, childRenderer.bounds, ref bounds, ref hasBounds);
            }

            return hasBounds;
        }

        public static void FitBoxColliderToVisibleGeometry(BoxCollider collider, GameObject target) {
            if (collider == null || target == null) {
                return;
            }

            if (!TryGetVisibleLocalBounds(target, out var bounds)) {
                collider.center = Vector3.zero;
                collider.size = Vector3.one * 0.5f;
                return;
            }

            collider.center = bounds.center;
            collider.size = ClampBoxSize(bounds.size);
        }

        public static void NormalizeInteractionTriggerCollider(GameObject trigger, GameObject target, float fallbackRadius) {
            if (trigger == null) {
                return;
            }

            var interactionTrigger = trigger.GetComponent<OGInteractionTrigger>();
            if (interactionTrigger != null) {
                interactionTrigger.EnsureColliderFitDefaults();
            }

            var mode = interactionTrigger != null ? interactionTrigger.colliderFitMode : OGTriggerColliderFitMode.Auto;
            int maxBoxes = interactionTrigger != null ? interactionTrigger.maxCompositeBoxColliders : DefaultMaxCompositeBoxes;
            float padding = interactionTrigger != null ? interactionTrigger.colliderFitPadding : InteractionTriggerPadding;
            float singleBoxWasteRatio = interactionTrigger != null ? interactionTrigger.singleBoxWasteRatio : DefaultSingleBoxWasteRatio;
            NormalizeInteractionTriggerCollider(trigger, target, fallbackRadius, mode, maxBoxes, padding, singleBoxWasteRatio);
        }

        public static void NormalizeInteractionTriggerCollider(
            GameObject trigger,
            GameObject target,
            float fallbackRadius,
            OGTriggerColliderFitMode mode,
            int maxCompositeBoxes,
            float padding,
            float singleBoxWasteRatio) {
            if (trigger == null) {
                return;
            }

            int clampedMaxBoxes = Mathf.Clamp(maxCompositeBoxes, 1, 5);
            float clampedPadding = Mathf.Max(0f, padding);
            float clampedSingleBoxWasteRatio = Mathf.Max(1f, singleBoxWasteRatio);

            if (target != null && IsVisibleUniformSphere(target) && mode == OGTriggerColliderFitMode.Auto) {
                UseSphereTriggerForVisibleModel(trigger, target, fallbackRadius, clampedPadding);
                return;
            }

            if (mode == OGTriggerColliderFitMode.SingleBox) {
                UseBoxTriggerForVisibleModel(trigger, target, fallbackRadius, clampedPadding);
                return;
            }

            UseCompositeBoxTriggerForVisibleModel(trigger, target, fallbackRadius, clampedMaxBoxes, clampedPadding, clampedSingleBoxWasteRatio, mode);
        }

        public static bool TryGetVisibleBoundsInSpace(GameObject target, Transform space, out Bounds bounds) {
            bounds = new Bounds(Vector3.zero, Vector3.one);
            if (target == null || space == null) {
                return false;
            }

            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) {
                return false;
            }

            bool hasBounds = false;
            foreach (var renderer in renderers) {
                if (!IsModelRenderer(renderer)) {
                    continue;
                }

                EncapsulateWorldBounds(space, renderer.bounds, ref bounds, ref hasBounds);
            }

            return hasBounds;
        }

        public static List<Bounds> GetVisibleRendererBoundsInSpace(GameObject target, Transform space) {
            var bounds = new List<Bounds>();
            if (target == null || space == null) {
                return bounds;
            }

            foreach (var renderer in target.GetComponentsInChildren<Renderer>(true)) {
                if (!IsModelRenderer(renderer)) {
                    continue;
                }

                if (TryGetRendererBoundsInSpace(renderer, space, out var rendererBounds)) {
                    bounds.Add(rendererBounds);
                }
            }

            return bounds;
        }

        static void KeepSingleSphereCollider(GameObject target) {
            SphereCollider sphere = null;
            var colliders = target.GetComponents<Collider>();
            foreach (var collider in colliders) {
                if (collider == null || collider.isTrigger) {
                    continue;
                }

                if (collider is SphereCollider existingSphere && sphere == null) {
                    sphere = existingSphere;
                    continue;
                }

                SafeDestroy(collider);
            }

            if (sphere == null) {
                sphere = target.AddComponent<SphereCollider>();
            }

            sphere.isTrigger = false;
            sphere.center = Vector3.zero;
            sphere.radius = 0.5f;
        }

        static void UseBoxTriggerForVisibleModel(GameObject trigger, GameObject target, float fallbackRadius, float padding) {
            ClearColliders(trigger);
            BoxCollider box = trigger.AddComponent<BoxCollider>();

            box.isTrigger = true;
            if (target != null && TryGetPreciseVisibleBoundsInSpace(target, trigger.transform, out var bounds)) {
                box.center = bounds.center;
                box.size = ClampBoxSize(bounds.size + Vector3.one * padding);
                return;
            }

            float size = Mathf.Max(fallbackRadius * 2f, MinimumBoxThickness);
            box.center = Vector3.zero;
            box.size = Vector3.one * size;
        }

        static void UseCompositeBoxTriggerForVisibleModel(
            GameObject trigger,
            GameObject target,
            float fallbackRadius,
            int maxBoxes,
            float padding,
            float singleBoxWasteRatio,
            OGTriggerColliderFitMode mode) {
            var boxes = GetVisibleRendererBoundsInSpace(target, trigger.transform);
            if (boxes.Count == 0) {
                UseBoxTriggerForVisibleModel(trigger, target, fallbackRadius, padding);
                return;
            }

            Bounds whole = MergeAll(boxes);
            float sourceVolume = TotalVolume(boxes);
            float wholeRatio = sourceVolume > 0.0001f ? Volume(whole) / sourceVolume : 1f;
            if (mode == OGTriggerColliderFitMode.Auto && (boxes.Count <= 1 || wholeRatio <= singleBoxWasteRatio)) {
                UseSingleBoxTrigger(trigger, whole, padding);
                return;
            }

            var merged = new List<Bounds>(boxes);
            MergeBoxesToMinimumUsefulCount(merged, maxBoxes);
            if (merged.Count == 1) {
                UseSingleBoxTrigger(trigger, merged[0], padding);
                return;
            }

            ClearColliders(trigger);
            foreach (var bounds in merged) {
                var box = trigger.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = bounds.center;
                box.size = ClampBoxSize(bounds.size + Vector3.one * padding);
            }
        }

        static void UseSingleBoxTrigger(GameObject trigger, Bounds bounds, float padding) {
            ClearColliders(trigger);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = bounds.center;
            box.size = ClampBoxSize(bounds.size + Vector3.one * padding);
        }

        static void UseSphereTriggerForVisibleModel(GameObject trigger, GameObject target, float fallbackRadius, float padding) {
            ClearColliders(trigger);
            SphereCollider sphere = trigger.AddComponent<SphereCollider>();

            sphere.isTrigger = true;
            if (target != null && TryGetPreciseVisibleBoundsInSpace(target, trigger.transform, out var bounds)) {
                sphere.center = bounds.center;
                sphere.radius = Mathf.Max(bounds.extents.x, Mathf.Max(bounds.extents.y, bounds.extents.z)) + padding * 0.5f;
                return;
            }

            sphere.center = Vector3.zero;
            sphere.radius = Mathf.Max(fallbackRadius, MinimumBoxThickness);
        }

        static bool TryGetPreciseVisibleBoundsInSpace(GameObject target, Transform space, out Bounds bounds) {
            bounds = new Bounds(Vector3.zero, Vector3.one);
            var rendererBounds = GetVisibleRendererBoundsInSpace(target, space);
            if (rendererBounds.Count == 0) {
                return false;
            }

            bounds = MergeAll(rendererBounds);
            return true;
        }

        static bool TryGetRendererBoundsInSpace(Renderer renderer, Transform space, out Bounds bounds) {
            bounds = new Bounds(Vector3.zero, Vector3.one);
            if (renderer == null || space == null) {
                return false;
            }

            Bounds localBounds;
            var meshFilter = renderer.GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null) {
                localBounds = meshFilter.sharedMesh.bounds;
            }
            else {
                localBounds = renderer.localBounds;
            }

            EncapsulateLocalBoundsInSpace(renderer.transform, localBounds, space, out bounds);
            return true;
        }

        static void MergeBoxesToMinimumUsefulCount(List<Bounds> boxes, int maxBoxes) {
            if (boxes == null) {
                return;
            }

            int clampedMax = Mathf.Clamp(maxBoxes, 1, 5);
            while (boxes.Count > 1) {
                int bestA = -1;
                int bestB = -1;
                Bounds bestMerged = new Bounds();
                float bestWasteRatio = float.MaxValue;

                for (int i = 0; i < boxes.Count; i++) {
                    for (int j = i + 1; j < boxes.Count; j++) {
                        var merged = boxes[i];
                        merged.Encapsulate(boxes[j]);
                        float sourceVolume = Volume(boxes[i]) + Volume(boxes[j]);
                        float wasteRatio = sourceVolume > 0.0001f ? Mathf.Max(0f, Volume(merged) - sourceVolume) / sourceVolume : 0f;
                        if (wasteRatio < bestWasteRatio) {
                            bestWasteRatio = wasteRatio;
                            bestA = i;
                            bestB = j;
                            bestMerged = merged;
                        }
                    }
                }

                if (bestA < 0 || bestB < 0) {
                    return;
                }

                if (boxes.Count <= clampedMax && bestWasteRatio > CompositeMergeWasteLimit) {
                    return;
                }

                boxes[bestA] = bestMerged;
                boxes.RemoveAt(bestB);
            }
        }

        static Bounds MergeAll(List<Bounds> boxes) {
            if (boxes == null || boxes.Count == 0) {
                return new Bounds(Vector3.zero, Vector3.one);
            }

            var merged = boxes[0];
            for (int i = 1; i < boxes.Count; i++) {
                merged.Encapsulate(boxes[i]);
            }

            return merged;
        }

        static float TotalVolume(List<Bounds> boxes) {
            float total = 0f;
            if (boxes == null) {
                return total;
            }

            foreach (var box in boxes) {
                total += Volume(box);
            }

            return total;
        }

        static float Volume(Bounds bounds) {
            Vector3 size = ClampBoxSize(bounds.size);
            return size.x * size.y * size.z;
        }

        static bool IsModelRenderer(Renderer renderer) {
            if (renderer == null) {
                return false;
            }

            string objectName = renderer.gameObject.name;
            if (!string.IsNullOrEmpty(objectName) && objectName.StartsWith("OG_Label_")) {
                return false;
            }

            string rendererTypeName = renderer.GetType().Name;
            return rendererTypeName.IndexOf("Text", System.StringComparison.OrdinalIgnoreCase) < 0;
        }

        static bool IsNearlyUniformScale(Vector3 scale) {
            float x = Mathf.Abs(scale.x);
            float y = Mathf.Abs(scale.y);
            float z = Mathf.Abs(scale.z);
            float max = Mathf.Max(x, Mathf.Max(y, z));
            if (max <= 0.0001f) {
                return true;
            }

            return Mathf.Abs(x - y) / max <= UniformScaleTolerance
                && Mathf.Abs(x - z) / max <= UniformScaleTolerance
                && Mathf.Abs(y - z) / max <= UniformScaleTolerance;
        }

        static Vector3 ClampBoxSize(Vector3 size) {
            return new Vector3(
                Mathf.Max(Mathf.Abs(size.x), MinimumBoxThickness),
                Mathf.Max(Mathf.Abs(size.y), MinimumBoxThickness),
                Mathf.Max(Mathf.Abs(size.z), MinimumBoxThickness));
        }

        static void EncapsulateLocalBoundsInSpace(Transform source, Bounds localBounds, Transform space, out Bounds spaceBounds) {
            Vector3 min = localBounds.min;
            Vector3 max = localBounds.max;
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

            bool hasBounds = false;
            spaceBounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var corner in corners) {
                Vector3 localPoint = space.InverseTransformPoint(source.TransformPoint(corner));
                if (!hasBounds) {
                    spaceBounds = new Bounds(localPoint, Vector3.zero);
                    hasBounds = true;
                }
                else {
                    spaceBounds.Encapsulate(localPoint);
                }
            }
        }

        static void EncapsulateWorldBounds(Transform target, Bounds worldBounds, ref Bounds localBounds, ref bool hasBounds) {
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
                Vector3 localCorner = target.InverseTransformPoint(corner);
                if (!hasBounds) {
                    localBounds = new Bounds(localCorner, Vector3.zero);
                    hasBounds = true;
                }
                else {
                    localBounds.Encapsulate(localCorner);
                }
            }
        }

        static void SafeDestroy(Object target) {
            if (target == null) {
                return;
            }

            if (Application.isPlaying) {
                Object.Destroy(target);
            }
            else {
                Object.DestroyImmediate(target);
            }
        }

        static void ClearColliders(GameObject target) {
            if (target == null) {
                return;
            }

            foreach (var collider in target.GetComponents<Collider>()) {
                SafeDestroy(collider);
            }
        }
    }
}
