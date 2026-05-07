using TMPro;
using UnityEngine;

namespace OneGamePrototype {

    public static class OGTMPFontProvider {
        const string FontResourcePath = "OG_TMP_HYQiHei";
        static TMP_FontAsset cachedFontAsset;

        public static TMP_FontAsset FontAsset {
            get {
                if (cachedFontAsset == null) {
                    cachedFontAsset = Resources.Load<TMP_FontAsset>(FontResourcePath);
                }

                return cachedFontAsset;
            }
        }
    }
}
