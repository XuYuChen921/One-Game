using System;
using UnityEngine;

namespace OneGamePrototype {

    [Serializable]
    public struct OGBodySlotLayoutSpec {
        public string slotId;
        public Vector3 localPosition;
        public float minHeight;
        public float maxHeight;
        public float radius;

        public OGBodySlotLayoutSpec(string id, Vector3 position, float min, float max, float slotRadius) {
            slotId = id;
            localPosition = position;
            minHeight = min;
            maxHeight = max;
            radius = slotRadius;
        }
    }

    public static class OGBodySlotLayoutDefaults {
        public const float ReferenceHeight = 1.65f;

        public static readonly OGBodySlotLayoutSpec[] Slots = {
            new OGBodySlotLayoutSpec("WaistFront_L", new Vector3(-0.18f, 0.78f, 0.24f), 0.58f, 0.88f, 0.11f),
            new OGBodySlotLayoutSpec("WaistFront_R", new Vector3(0.18f, 0.78f, 0.24f), 0.58f, 0.88f, 0.11f),
            new OGBodySlotLayoutSpec("WaistSide_L", new Vector3(-0.32f, 0.78f, 0.01f), 0.58f, 0.88f, 0.11f),
            new OGBodySlotLayoutSpec("WaistSide_R", new Vector3(0.32f, 0.78f, 0.01f), 0.58f, 0.88f, 0.11f),
            new OGBodySlotLayoutSpec("Chest_L", new Vector3(-0.18f, 1.02f, 0.22f), 0.82f, 1.12f, 0.1f),
            new OGBodySlotLayoutSpec("Chest_R", new Vector3(0.18f, 1.02f, 0.22f), 0.82f, 1.12f, 0.1f),
            new OGBodySlotLayoutSpec("Scapula_L", new Vector3(-0.20f, 1.10f, -0.20f), 0.90f, 1.20f, 0.12f),
            new OGBodySlotLayoutSpec("Scapula_R", new Vector3(0.20f, 1.10f, -0.20f), 0.90f, 1.20f, 0.12f)
        };

        public static bool IsKnownSlotId(string slotId) {
            if (string.IsNullOrEmpty(slotId)) {
                return false;
            }

            foreach (var slot in Slots) {
                if (slot.slotId == slotId) {
                    return true;
                }
            }

            return false;
        }
    }

}
