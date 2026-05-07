using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public static class OGStandardToUrpLitConverter {
        const string DataPath = "Assets/Gameplay/OneGamePrototype/Data";
        const string ReportPath = DataPath + "/OG_StandardToUrpLitReport.md";
        const string StandardShaderName = "Standard";
        const string StandardSpecularShaderName = "Standard (Specular setup)";
        const string MobileDiffuseShaderName = "Mobile/Diffuse";
        const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        [MenuItem("OneGame/Tools/Materials/Scan Standard And Mobile Diffuse Materials")]
        public static void ScanStandardMaterialsMenu() {
            RunConversion(true);
        }

        [MenuItem("OneGame/Tools/Materials/Convert Standard And Mobile Diffuse Materials To URP Lit")]
        public static void ConvertStandardMaterialsMenu() {
            if (!EditorUtility.DisplayDialog(
                    "转换旧 Shader 材质",
                    "将扫描 Assets 内所有使用 Standard / Standard (Specular setup) / Mobile/Diffuse 的材质，并原地转换为 Universal Render Pipeline/Lit。\n\n建议先确认版本控制或备份已经就绪。",
                    "开始转换",
                    "取消")) {
                return;
            }

            RunConversion(false);
        }

        public static void ConvertStandardMaterialsBatch() {
            RunConversion(false);
        }

        public static void ScanStandardMaterialsBatch() {
            RunConversion(true);
        }

        static ConversionSummary RunConversion(bool scanOnly) {
            var urpLitShader = Shader.Find(UrpLitShaderName);
            if (urpLitShader == null) {
                throw new InvalidOperationException("找不到 URP Lit Shader: " + UrpLitShaderName);
            }

            EnsureFolders();

            var summary = new ConversionSummary();
            var report = new StringBuilder();
            report.AppendLine("# Legacy Shader To URP Lit Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine("Mode: " + (scanOnly ? "Scan Only" : "Convert"));
            report.AppendLine();

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
            Array.Sort(guids, StringComparer.Ordinal);

            foreach (string guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null) {
                    continue;
                }

                string shaderName = material.shader.name;
                if (!IsConvertibleShader(shaderName)) {
                    continue;
                }

                summary.ConvertibleMaterialCount++;
                report.AppendLine("- `" + path + "`: " + shaderName);

                if (scanOnly) {
                    continue;
                }

                try {
                    ConvertMaterial(material, urpLitShader, shaderName);
                    EditorUtility.SetDirty(material);
                    summary.ConvertedCount++;
                }
                catch (Exception ex) {
                    summary.ErrorCount++;
                    report.AppendLine("  - Error: " + ex.Message);
                    Debug.LogError("材质转换失败: " + path + "\n" + ex);
                }
            }

            report.AppendLine();
            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Convertible materials found: " + summary.ConvertibleMaterialCount);
            report.AppendLine("- Converted: " + summary.ConvertedCount);
            report.AppendLine("- Errors: " + summary.ErrorCount);

            File.WriteAllText(ReportPath, report.ToString());

            if (!scanOnly) {
                AssetDatabase.SaveAssets();
            }

            AssetDatabase.Refresh();

            string message = scanOnly
                ? "旧 Shader 材质扫描完成，数量: " + summary.ConvertibleMaterialCount + "。报告: " + ReportPath
                : "旧 Shader 到 URP Lit 转换完成，成功: " + summary.ConvertedCount + "，错误: " + summary.ErrorCount + "。报告: " + ReportPath;

            if (summary.ErrorCount > 0) {
                Debug.LogError(message);
            }
            else {
                Debug.Log(message);
            }

            return summary;
        }

        static void ConvertMaterial(Material material, Shader urpLitShader, string oldShaderName) {
            var snapshot = StandardMaterialSnapshot.Capture(material);
            Undo.RecordObject(material, "Convert Legacy Material To URP Lit");

            material.shader = urpLitShader;

            ApplyWorkflow(material, oldShaderName, snapshot);
            ApplySurface(material, snapshot);
            ApplyMainMaps(material, snapshot);
            ApplySecondaryMaps(material, snapshot);
            ApplyEmission(material, snapshot);
            ApplyRenderState(material, snapshot);
            ApplyKeywords(material);
        }

        static void ApplyWorkflow(Material material, string oldShaderName, StandardMaterialSnapshot snapshot) {
            if (oldShaderName == MobileDiffuseShaderName) {
                SetFloat(material, "_WorkflowMode", 1f);
                SetFloat(material, "_Metallic", 0f);
                SetTexture(material, "_MetallicGlossMap", null, Vector2.one, Vector2.zero);
                SetFloat(material, "_Smoothness", 0f);
                SetFloat(material, "_SpecularHighlights", 0f);
                SetFloat(material, "_EnvironmentReflections", 0f);
                return;
            }

            bool specularWorkflow = oldShaderName == StandardSpecularShaderName;
            SetFloat(material, "_WorkflowMode", specularWorkflow ? 0f : 1f);

            if (specularWorkflow) {
                SetColor(material, "_SpecColor", snapshot.SpecColor);
                SetTexture(material, "_SpecGlossMap", snapshot.SpecGlossMap, snapshot.SpecGlossMapScale, snapshot.SpecGlossMapOffset);
            }
            else {
                SetFloat(material, "_Metallic", snapshot.Metallic);
                SetTexture(material, "_MetallicGlossMap", snapshot.MetallicGlossMap, snapshot.MetallicGlossMapScale, snapshot.MetallicGlossMapOffset);
            }

            SetFloat(material, "_Smoothness", snapshot.Smoothness);
            SetFloat(material, "_SpecularHighlights", snapshot.SpecularHighlights);
            SetFloat(material, "_EnvironmentReflections", snapshot.GlossyReflections);
        }

        static void ApplySurface(Material material, StandardMaterialSnapshot snapshot) {
            bool alphaClip = Mathf.Approximately(snapshot.Mode, 1f);
            bool transparent = snapshot.Mode >= 2f;

            SetFloat(material, "_Surface", transparent ? 1f : 0f);
            SetFloat(material, "_Blend", Mathf.Approximately(snapshot.Mode, 3f) ? 1f : 0f);
            SetFloat(material, "_AlphaClip", alphaClip ? 1f : 0f);
            SetFloat(material, "_Cutoff", snapshot.Cutoff);
            SetFloat(material, "_Cull", snapshot.Cull);
        }

        static void ApplyMainMaps(Material material, StandardMaterialSnapshot snapshot) {
            SetColor(material, "_BaseColor", snapshot.Color);
            SetTexture(material, "_BaseMap", snapshot.MainTex, snapshot.MainTexScale, snapshot.MainTexOffset);

            SetTexture(material, "_BumpMap", snapshot.BumpMap, snapshot.BumpMapScale, snapshot.BumpMapOffset);
            SetFloat(material, "_BumpScale", snapshot.BumpScale);

            SetTexture(material, "_ParallaxMap", snapshot.ParallaxMap, snapshot.ParallaxMapScale, snapshot.ParallaxMapOffset);
            SetFloat(material, "_Parallax", snapshot.Parallax);

            SetTexture(material, "_OcclusionMap", snapshot.OcclusionMap, snapshot.OcclusionMapScale, snapshot.OcclusionMapOffset);
            SetFloat(material, "_OcclusionStrength", snapshot.OcclusionStrength);
        }

        static void ApplySecondaryMaps(Material material, StandardMaterialSnapshot snapshot) {
            SetTexture(material, "_DetailMask", snapshot.DetailMask, snapshot.DetailMaskScale, snapshot.DetailMaskOffset);
            SetTexture(material, "_DetailAlbedoMap", snapshot.DetailAlbedoMap, snapshot.DetailAlbedoMapScale, snapshot.DetailAlbedoMapOffset);
            SetTexture(material, "_DetailNormalMap", snapshot.DetailNormalMap, snapshot.DetailNormalMapTextureScale, snapshot.DetailNormalMapOffset);
            SetFloat(material, "_DetailNormalMapScale", snapshot.DetailNormalMapScale);
        }

        static void ApplyEmission(Material material, StandardMaterialSnapshot snapshot) {
            SetColor(material, "_EmissionColor", snapshot.EmissionColor);
            SetTexture(material, "_EmissionMap", snapshot.EmissionMap, snapshot.EmissionMapScale, snapshot.EmissionMapOffset);

            if (snapshot.EmissionEnabled || snapshot.EmissionMap != null || snapshot.EmissionColor.maxColorComponent > 0f) {
                material.globalIlluminationFlags = snapshot.GlobalIlluminationFlags;
            }
            else {
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
        }

        static void ApplyRenderState(Material material, StandardMaterialSnapshot snapshot) {
            bool cutout = Mathf.Approximately(snapshot.Mode, 1f);
            bool fade = Mathf.Approximately(snapshot.Mode, 2f);
            bool transparent = snapshot.Mode >= 2f;

            if (!transparent && !cutout) {
                material.renderQueue = snapshot.RenderQueue >= 0 ? snapshot.RenderQueue : -1;
                SetFloat(material, "_ZWrite", 1f);
                SetFloat(material, "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                SetFloat(material, "_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                return;
            }

            if (cutout) {
                material.renderQueue = snapshot.RenderQueue >= 0 ? snapshot.RenderQueue : (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                SetFloat(material, "_ZWrite", 1f);
                SetFloat(material, "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                SetFloat(material, "_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                return;
            }

            material.renderQueue = snapshot.RenderQueue >= 0 ? snapshot.RenderQueue : (int)UnityEngine.Rendering.RenderQueue.Transparent;
            SetFloat(material, "_ZWrite", snapshot.ZWrite);

            if (fade) {
                SetFloat(material, "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                SetFloat(material, "_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            else {
                SetFloat(material, "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                SetFloat(material, "_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
        }

        static void ApplyKeywords(Material material) {
            SetKeyword(material, "_ALPHATEST_ON", GetFloat(material, "_AlphaClip", 0f) > 0.5f);
            SetKeyword(material, "_SURFACE_TYPE_TRANSPARENT", GetFloat(material, "_Surface", 0f) > 0.5f);
            SetKeyword(material, "_ALPHAPREMULTIPLY_ON", GetFloat(material, "_Surface", 0f) > 0.5f && Mathf.Approximately(GetFloat(material, "_Blend", 0f), 1f));
            SetKeyword(material, "_METALLICSPECGLOSSMAP", material.HasProperty("_MetallicGlossMap") && material.GetTexture("_MetallicGlossMap") != null);
            SetKeyword(material, "_SPECGLOSSMAP", material.HasProperty("_SpecGlossMap") && material.GetTexture("_SpecGlossMap") != null);
            SetKeyword(material, "_NORMALMAP", material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") != null);
            SetKeyword(material, "_PARALLAXMAP", material.HasProperty("_ParallaxMap") && material.GetTexture("_ParallaxMap") != null);
            SetKeyword(material, "_OCCLUSIONMAP", material.HasProperty("_OcclusionMap") && material.GetTexture("_OcclusionMap") != null);
            SetKeyword(material, "_EMISSION", (material.HasProperty("_EmissionMap") && material.GetTexture("_EmissionMap") != null) || (material.HasProperty("_EmissionColor") && material.GetColor("_EmissionColor").maxColorComponent > 0f));
        }

        static bool IsConvertibleShader(string shaderName) {
            return shaderName == StandardShaderName
                || shaderName == StandardSpecularShaderName
                || shaderName == MobileDiffuseShaderName;
        }

        static void EnsureFolders() {
            if (!AssetDatabase.IsValidFolder(DataPath)) {
                AssetDatabase.CreateFolder("Assets/Gameplay/OneGamePrototype", "Data");
            }
        }

        static float GetFloat(Material material, string propertyName, float fallback) {
            return material.HasProperty(propertyName) ? material.GetFloat(propertyName) : fallback;
        }

        static Color GetColor(Material material, string propertyName, Color fallback) {
            return material.HasProperty(propertyName) ? material.GetColor(propertyName) : fallback;
        }

        static Texture GetTexture(Material material, string propertyName) {
            return material.HasProperty(propertyName) ? material.GetTexture(propertyName) : null;
        }

        static Vector2 GetTextureScale(Material material, string propertyName) {
            return material.HasProperty(propertyName) ? material.GetTextureScale(propertyName) : Vector2.one;
        }

        static Vector2 GetTextureOffset(Material material, string propertyName) {
            return material.HasProperty(propertyName) ? material.GetTextureOffset(propertyName) : Vector2.zero;
        }

        static bool HasKeyword(Material material, string keyword) {
            var keywords = material.shaderKeywords;
            for (int i = 0; i < keywords.Length; i++) {
                if (keywords[i] == keyword) {
                    return true;
                }
            }

            return false;
        }

        static void SetFloat(Material material, string propertyName, float value) {
            if (material.HasProperty(propertyName)) {
                material.SetFloat(propertyName, value);
            }
        }

        static void SetColor(Material material, string propertyName, Color value) {
            if (material.HasProperty(propertyName)) {
                material.SetColor(propertyName, value);
            }
        }

        static void SetTexture(Material material, string propertyName, Texture texture, Vector2 scale, Vector2 offset) {
            if (!material.HasProperty(propertyName)) {
                return;
            }

            material.SetTexture(propertyName, texture);
            material.SetTextureScale(propertyName, scale);
            material.SetTextureOffset(propertyName, offset);
        }

        static void SetKeyword(Material material, string keyword, bool enabled) {
            if (enabled) {
                material.EnableKeyword(keyword);
            }
            else {
                material.DisableKeyword(keyword);
            }
        }

        struct ConversionSummary {
            public int ConvertibleMaterialCount;
            public int ConvertedCount;
            public int ErrorCount;
        }

        sealed class StandardMaterialSnapshot {
            public float Mode;
            public float Cutoff;
            public float Metallic;
            public float Smoothness;
            public float BumpScale;
            public float Parallax;
            public float OcclusionStrength;
            public float DetailNormalMapScale;
            public float SpecularHighlights;
            public float GlossyReflections;
            public float ZWrite;
            public float Cull;
            public int RenderQueue;
            public bool EmissionEnabled;
            public Color Color;
            public Color SpecColor;
            public Color EmissionColor;
            public MaterialGlobalIlluminationFlags GlobalIlluminationFlags;
            public Texture MainTex;
            public Texture MetallicGlossMap;
            public Texture SpecGlossMap;
            public Texture BumpMap;
            public Texture ParallaxMap;
            public Texture OcclusionMap;
            public Texture EmissionMap;
            public Texture DetailMask;
            public Texture DetailAlbedoMap;
            public Texture DetailNormalMap;
            public Vector2 MainTexScale;
            public Vector2 MetallicGlossMapScale;
            public Vector2 SpecGlossMapScale;
            public Vector2 BumpMapScale;
            public Vector2 ParallaxMapScale;
            public Vector2 OcclusionMapScale;
            public Vector2 EmissionMapScale;
            public Vector2 DetailMaskScale;
            public Vector2 DetailAlbedoMapScale;
            public Vector2 DetailNormalMapTextureScale;
            public Vector2 MainTexOffset;
            public Vector2 MetallicGlossMapOffset;
            public Vector2 SpecGlossMapOffset;
            public Vector2 BumpMapOffset;
            public Vector2 ParallaxMapOffset;
            public Vector2 OcclusionMapOffset;
            public Vector2 EmissionMapOffset;
            public Vector2 DetailMaskOffset;
            public Vector2 DetailAlbedoMapOffset;
            public Vector2 DetailNormalMapOffset;

            public static StandardMaterialSnapshot Capture(Material material) {
                return new StandardMaterialSnapshot {
                    Mode = GetFloat(material, "_Mode", 0f),
                    Cutoff = GetFloat(material, "_Cutoff", 0.5f),
                    Metallic = GetFloat(material, "_Metallic", 0f),
                    Smoothness = GetFloat(material, "_Glossiness", GetFloat(material, "_GlossMapScale", 0.5f)),
                    BumpScale = GetFloat(material, "_BumpScale", 1f),
                    Parallax = GetFloat(material, "_Parallax", 0.02f),
                    OcclusionStrength = GetFloat(material, "_OcclusionStrength", 1f),
                    DetailNormalMapScale = GetFloat(material, "_DetailNormalMapScale", 1f),
                    SpecularHighlights = GetFloat(material, "_SpecularHighlights", 1f),
                    GlossyReflections = GetFloat(material, "_GlossyReflections", 1f),
                    ZWrite = GetFloat(material, "_ZWrite", 1f),
                    Cull = GetFloat(material, "_Cull", 2f),
                    RenderQueue = material.renderQueue,
                    EmissionEnabled = HasKeyword(material, "_EMISSION"),
                    Color = GetColor(material, "_Color", Color.white),
                    SpecColor = GetColor(material, "_SpecColor", Color.gray),
                    EmissionColor = GetColor(material, "_EmissionColor", Color.black),
                    GlobalIlluminationFlags = material.globalIlluminationFlags,
                    MainTex = GetTexture(material, "_MainTex"),
                    MetallicGlossMap = GetTexture(material, "_MetallicGlossMap"),
                    SpecGlossMap = GetTexture(material, "_SpecGlossMap"),
                    BumpMap = GetTexture(material, "_BumpMap"),
                    ParallaxMap = GetTexture(material, "_ParallaxMap"),
                    OcclusionMap = GetTexture(material, "_OcclusionMap"),
                    EmissionMap = GetTexture(material, "_EmissionMap"),
                    DetailMask = GetTexture(material, "_DetailMask"),
                    DetailAlbedoMap = GetTexture(material, "_DetailAlbedoMap"),
                    DetailNormalMap = GetTexture(material, "_DetailNormalMap"),
                    MainTexScale = GetTextureScale(material, "_MainTex"),
                    MetallicGlossMapScale = GetTextureScale(material, "_MetallicGlossMap"),
                    SpecGlossMapScale = GetTextureScale(material, "_SpecGlossMap"),
                    BumpMapScale = GetTextureScale(material, "_BumpMap"),
                    ParallaxMapScale = GetTextureScale(material, "_ParallaxMap"),
                    OcclusionMapScale = GetTextureScale(material, "_OcclusionMap"),
                    EmissionMapScale = GetTextureScale(material, "_EmissionMap"),
                    DetailMaskScale = GetTextureScale(material, "_DetailMask"),
                    DetailAlbedoMapScale = GetTextureScale(material, "_DetailAlbedoMap"),
                    DetailNormalMapTextureScale = GetTextureScale(material, "_DetailNormalMap"),
                    MainTexOffset = GetTextureOffset(material, "_MainTex"),
                    MetallicGlossMapOffset = GetTextureOffset(material, "_MetallicGlossMap"),
                    SpecGlossMapOffset = GetTextureOffset(material, "_SpecGlossMap"),
                    BumpMapOffset = GetTextureOffset(material, "_BumpMap"),
                    ParallaxMapOffset = GetTextureOffset(material, "_ParallaxMap"),
                    OcclusionMapOffset = GetTextureOffset(material, "_OcclusionMap"),
                    EmissionMapOffset = GetTextureOffset(material, "_EmissionMap"),
                    DetailMaskOffset = GetTextureOffset(material, "_DetailMask"),
                    DetailAlbedoMapOffset = GetTextureOffset(material, "_DetailAlbedoMap"),
                    DetailNormalMapOffset = GetTextureOffset(material, "_DetailNormalMap")
                };
            }
        }
    }
}
