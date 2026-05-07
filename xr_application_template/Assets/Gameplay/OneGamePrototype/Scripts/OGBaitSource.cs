using UnityEngine;

namespace OneGamePrototype {

    public class OGBaitSource : MonoBehaviour {
        public string baitType = "vegetable";
        public float attractionRange = 7f;
        public bool consumedOnUse;

        public bool Matches(string desiredBaitType) {
            return string.IsNullOrEmpty(desiredBaitType) || baitType == desiredBaitType;
        }
    }
}
