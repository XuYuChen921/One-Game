using UnityEditor;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public class OGUIArtImporter : AssetPostprocessor {
        const string UIArtPath = "Assets/Gameplay/OneGamePrototype/UIArt/";

        void OnPreprocessTexture() {
            if (!assetPath.StartsWith(UIArtPath)) {
                return;
            }

            var importer = assetImporter as TextureImporter;
            if (importer == null) {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100f;
        }

        [MenuItem("OneGame/UI Art/Reimport UI Art Sprites")]
        public static void ReimportUIArtSprites() {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UIArtPath.TrimEnd('/') });
            foreach (string guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path)) {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }

            Debug.Log("OneGame UI art sprites reimported: " + guids.Length);
        }
    }
}
