using UnityEngine;

namespace OneGamePrototype {

    public class OGWeaponHitbox : MonoBehaviour {
        public OGWeapon owner;

        void OnCollisionEnter(Collision collision) {
            if (owner != null) {
                owner.HandleCollision(collision);
            }
        }
    }
}
