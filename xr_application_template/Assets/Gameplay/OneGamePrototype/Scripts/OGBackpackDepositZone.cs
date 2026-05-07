using UnityEngine;

namespace OneGamePrototype {

    public class OGBackpackDepositZone : MonoBehaviour {
        public OGBackpack backpack;

        void OnTriggerEnter(Collider other) {
            TryStore(other);
        }

        void OnTriggerStay(Collider other) {
            TryStore(other);
        }

        void TryStore(Collider other) {
            if (backpack == null || other == null) {
                return;
            }

            var pickup = other.GetComponentInParent<OGPickupItem>();
            if (pickup == null) {
                return;
            }

            backpack.TryStorePickup(pickup);
        }
    }
}
