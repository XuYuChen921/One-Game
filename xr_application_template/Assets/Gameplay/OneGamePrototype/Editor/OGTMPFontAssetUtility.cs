using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public static class OGTMPFontAssetUtility {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ResourcesPath = RootPath + "/Resources";
        const string FontAssetPath = ResourcesPath + "/OG_TMP_HYQiHei.asset";
        const string PreferredFontPath = "Assets/Gameplay/Font/HYQiHei_55S.ttf";

        public static TMP_FontAsset GetOrCreateFontAsset() {
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset != null) {
                if (IsUsable(fontAsset)) {
                    EnsureDynamic(fontAsset);
                    return fontAsset;
                }

                AssetDatabase.DeleteAsset(FontAssetPath);
                AssetDatabase.SaveAssets();
            }

            EnsureResourcesFolder();
            var sourceFont = LoadSourceFont();
            if (sourceFont == null) {
                Debug.LogWarning("OneGame TMP 中文字体源文件未找到，临时使用 TMP 默认字体。");
                return TMP_Settings.defaultFontAsset;
            }

            fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
            fontAsset.name = "OG_TMP_HYQiHei";
            EnsureDynamic(fontAsset);
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
            EnsurePersistentAtlasAndMaterial(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame TMP 中文字体资产已生成: " + FontAssetPath);
            return fontAsset;
        }

        static bool IsUsable(TMP_FontAsset fontAsset) {
            return fontAsset != null
                && fontAsset.atlasTextures != null
                && fontAsset.atlasTextures.Length > 0
                && fontAsset.atlasTextures[0] != null
                && fontAsset.atlasTextures[0].width > 0
                && fontAsset.atlasTextures[0].height > 0
                && fontAsset.material != null;
        }

        static void EnsurePersistentAtlasAndMaterial(TMP_FontAsset fontAsset) {
            int atlasWidth = Mathf.Max(1024, fontAsset.atlasWidth);
            int atlasHeight = Mathf.Max(1024, fontAsset.atlasHeight);
            int atlasPadding = Mathf.Max(1, fontAsset.atlasPadding);

            var texture = new Texture2D(atlasWidth, atlasHeight, TextureFormat.Alpha8, false);
            texture.name = fontAsset.name + " Atlas";
            texture.SetPixels32(new Color32[atlasWidth * atlasHeight]);
            texture.Apply(false, false);

            fontAsset.atlasTextures = new[] { texture };
            AssetDatabase.AddObjectToAsset(texture, fontAsset);

            Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (shader == null) {
                shader = Shader.Find("TextMeshPro/Distance Field");
            }

            var material = new Material(shader);
            material.name = fontAsset.name + " Material";
            material.SetTexture(ShaderUtilities.ID_MainTex, texture);
            material.SetFloat(ShaderUtilities.ID_TextureWidth, atlasWidth);
            material.SetFloat(ShaderUtilities.ID_TextureHeight, atlasHeight);
            material.SetFloat(ShaderUtilities.ID_GradientScale, atlasPadding + 1);
            material.SetFloat(ShaderUtilities.ID_WeightNormal, fontAsset.normalStyle);
            material.SetFloat(ShaderUtilities.ID_WeightBold, fontAsset.boldStyle);

            fontAsset.material = material;
            AssetDatabase.AddObjectToAsset(material, fontAsset);
            EditorUtility.SetDirty(fontAsset);
        }

        static void EnsureDynamic(TMP_FontAsset fontAsset) {
            if (fontAsset == null) {
                return;
            }

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            EditorUtility.SetDirty(fontAsset);
        }

        static void EnsureResourcesFolder() {
            if (!AssetDatabase.IsValidFolder(RootPath)) {
                Directory.CreateDirectory(RootPath);
            }

            if (!AssetDatabase.IsValidFolder(ResourcesPath)) {
                AssetDatabase.CreateFolder(RootPath, "Resources");
            }
        }

        static Font LoadSourceFont() {
            var font = AssetDatabase.LoadAssetAtPath<Font>(PreferredFontPath);
            if (font != null) {
                return font;
            }

            string[] guids = AssetDatabase.FindAssets("HYQiHei t:Font", new[] { "Assets/Gameplay/Font" });
            foreach (string guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                font = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (font != null) {
                    return font;
                }
            }

            return null;
        }
    }
}
