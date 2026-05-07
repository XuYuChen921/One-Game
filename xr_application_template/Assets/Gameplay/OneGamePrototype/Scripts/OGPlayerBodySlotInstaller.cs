using BNG;
using UnityEngine;

namespace OneGamePrototype {

    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class OGPlayerBodySlotInstaller : MonoBehaviour {
        public bool createEditorPreviewSlots = true;
        public bool lockAuthoringRootToPlayer = true;
        public bool hideAuthoringSlotsAtRuntime = true;
        public Transform authoringRoot;

        void Reset() {
            EnsureEditorPreviewSlots();
        }

        void OnValidate() {
            createEditorPreviewSlots = true;
        }

        void Awake() {
            if (Application.isPlaying) {
                Install();
            }
        }

        void Start() {
            if (Application.isPlaying) {
                Install();
            }
        }

        public void Install() {
            EnsureEditorPreviewSlots();
            var player = GetComponentInChildren<BNGPlayerController>(true);
            if (player == null) {
                player = FindObjectOfType<BNGPlayerController>(true);
            }

            OGPlayerBodySlotRig.Require().BindPlayer(player, GetAuthoringSlots());

            if (Application.isPlaying && hideAuthoringSlotsAtRuntime && authoringRoot != null) {
                authoringRoot.gameObject.SetActive(false);
            }
        }

        public void EnsureEditorPreviewSlots() {
            if (!createEditorPreviewSlots) {
                return;
            }

            var root = RequireAuthoringRoot();
            if (root == null) {
                return;
            }

            SyncAuthoringRootToPlayer(root);

            foreach (var spec in OGBodySlotLayoutDefaults.Slots) {
                EnsureAnchor(root, spec);
            }
        }

        public OGBodySlotAnchor[] GetAuthoringSlots() {
            authoringRoot = FindAuthoringRoot();

            return authoringRoot != null ? authoringRoot.GetComponentsInChildren<OGBodySlotAnchor>(true) : new OGBodySlotAnchor[0];
        }

        Transform RequireAuthoringRoot() {
            authoringRoot = FindAuthoringRoot();
            if (authoringRoot != null) {
                return authoringRoot;
            }

            var root = new GameObject("OG_BodySlotAuthoring");
            root.transform.SetParent(transform, false);
            authoringRoot = root.transform;
            return authoringRoot;
        }

        Transform FindAuthoringRoot() {
            Transform best = null;
            int bestAnchorCount = -1;

            var direct = transform.Find("OG_BodySlotAuthoring");
            if (direct != null) {
                best = direct;
                bestAnchorCount = direct.GetComponentsInChildren<OGBodySlotAnchor>(true).Length;
            }

            foreach (var candidate in GetComponentsInChildren<Transform>(true)) {
                if (candidate != null && candidate.name == "OG_BodySlotAuthoring") {
                    int count = candidate.GetComponentsInChildren<OGBodySlotAnchor>(true).Length;
                    if (count > bestAnchorCount) {
                        best = candidate;
                        bestAnchorCount = count;
                    }
                }
            }

            return best;
        }

        void SyncAuthoringRootToPlayer(Transform root) {
            if (!lockAuthoringRootToPlayer || root == null) {
                return;
            }

            var player = GetComponentInChildren<BNGPlayerController>(true);
            if (player == null) {
                player = FindObjectOfType<BNGPlayerController>(true);
            }

            if (player == null) {
                return;
            }

            Vector3 forward = player.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) {
                forward = Vector3.forward;
            }

            root.position = player.transform.position;
            root.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        static void EnsureAnchor(Transform root, OGBodySlotLayoutSpec spec) {
            var anchorTransform = root.Find("OG_BodySlotAnchor_" + spec.slotId);
            bool created = false;
            if (anchorTransform == null) {
                var go = new GameObject("OG_BodySlotAnchor_" + spec.slotId);
                go.layer = 2;
                go.transform.SetParent(root, false);
                anchorTransform = go.transform;
                created = true;
            }

            var anchors = anchorTransform.GetComponents<OGBodySlotAnchor>();
            OGBodySlotAnchor anchor = null;
            if (anchors.Length == 0) {
                anchor = anchorTransform.gameObject.AddComponent<OGBodySlotAnchor>();
                created = true;
            }
            else {
                anchor = anchors[0];
                for (int i = 1; i < anchors.Length; i++) {
                    if (Application.isPlaying) {
                        Destroy(anchors[i]);
                    }
                    else {
                        DestroyImmediate(anchors[i]);
                    }
                }
            }

            anchor.ApplyLayoutSpec(spec, !created);

            var colliders = anchorTransform.GetComponents<SphereCollider>();
            SphereCollider collider = null;
            if (colliders.Length == 0) {
                collider = anchorTransform.gameObject.AddComponent<SphereCollider>();
            }
            else {
                collider = colliders[0];
                for (int i = 1; i < colliders.Length; i++) {
                    if (Application.isPlaying) {
                        Destroy(colliders[i]);
                    }
                    else {
                        DestroyImmediate(colliders[i]);
                    }
                }
            }

            collider.isTrigger = true;
            collider.radius = anchor.radius;
            collider.enabled = !Application.isPlaying;
        }
    }
}
