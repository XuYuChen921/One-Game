using UnityEngine;

namespace OneGamePrototype {

    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class OGBodySlotAnchor : MonoBehaviour {
        public string slotId;
        public float radius = 0.11f;
        public float minHeight = 0.58f;
        public float maxHeight = 0.88f;
        public float referenceHeight = OGBodySlotLayoutDefaults.ReferenceHeight;
        public Color editorColor = new Color(0.15f, 0.92f, 1f, 0.55f);

        public OGBodySlotLayoutSpec ToLayoutSpec() {
            Vector3 local = transform.localPosition;
            float min = Mathf.Min(minHeight, local.y);
            float max = Mathf.Max(maxHeight, local.y);
            return new OGBodySlotLayoutSpec(slotId, local, min, max, Mathf.Clamp(radius, 0.05f, 0.2f));
        }

        public void ApplyLayoutSpec(OGBodySlotLayoutSpec spec, bool keepEditedPosition) {
            slotId = spec.slotId;
            radius = Mathf.Clamp(spec.radius, 0.05f, 0.2f);
            minHeight = spec.minHeight;
            maxHeight = spec.maxHeight;
            referenceHeight = OGBodySlotLayoutDefaults.ReferenceHeight;

            if (!keepEditedPosition) {
                transform.localPosition = spec.localPosition;
                transform.localRotation = Quaternion.identity;
            }

            name = "OG_BodySlotAnchor_" + slotId;
            EnsurePreviewSphere();
        }

        public float HeightRatio() {
            return Mathf.Clamp(transform.localPosition.y / Mathf.Max(0.1f, referenceHeight), 0.1f, 1.2f);
        }

        void OnValidate() {
            radius = Mathf.Clamp(radius, 0.05f, 0.2f);
            referenceHeight = Mathf.Max(0.1f, referenceHeight);
            if (!string.IsNullOrEmpty(slotId)) {
                name = "OG_BodySlotAnchor_" + slotId;
            }
        }

        void OnDrawGizmos() {
            DrawGizmo(false);
        }

        void OnDrawGizmosSelected() {
            DrawGizmo(true);
        }

        void DrawGizmo(bool selected) {
            Color color = editorColor;
            if (selected) {
                color = new Color(1f, 0.78f, 0.24f, 0.9f);
            }

            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * radius * 1.4f);
        }

        void EnsurePreviewSphere() {
            Transform preview = transform.Find("PreviewSphere");
            if (preview == null) {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "PreviewSphere";
                go.transform.SetParent(transform, false);
                var collider = go.GetComponent<Collider>();
                if (collider != null) {
                    if (Application.isPlaying) {
                        Destroy(collider);
                    }
                    else {
                        DestroyImmediate(collider);
                    }
                }
                preview = go.transform;
            }

            preview.localPosition = Vector3.zero;
            preview.localRotation = Quaternion.identity;
            preview.localScale = Vector3.one * Mathf.Max(0.04f, radius * 0.65f);
        }
    }
}
